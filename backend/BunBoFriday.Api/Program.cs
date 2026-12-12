using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var allowedOrigins = builder.Configuration["CORS_ALLOWED_ORIGINS"]?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? ["http://localhost:5173", "http://localhost:5174"];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var connectionString = builder.Configuration["DATABASE_URL"] ?? builder.Configuration.GetConnectionString("Postgres");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Set DATABASE_URL to a PostgreSQL connection string before starting the API.");

var dataSourceBuilder = new NpgsqlDataSourceBuilder(PostgresConnectionString.Normalize(connectionString));
dataSourceBuilder.ConfigureTypeLoading(options => options.EnableTypeLoading(false));
var dataSource = dataSourceBuilder.Build();
builder.Services.AddSingleton(dataSource);
builder.Services.AddSingleton<DatabaseStore>();

var app = builder.Build();
app.UseCors();

var defaultMenu = new Menu(35000,
    [new("bun-to", "Bún to", "Large noodles", 0), new("bun-nho", "Bún nhỏ", "Small noodles", 0), new("mi-1", "Mì 1 gói", "1 pack noodles", 0), new("mi-15", "Mì 1,5 gói", "1.5 pack noodles", 0), new("mi-2", "Mì 2 gói", "2 packs noodles", 0)],
    [new("tai", "Tái", "Rare beef", 5000), new("nam", "Nạm", "Brisket", 5000), new("gan", "Gân", "Tendon", 5000), new("cha-bo", "Chả bò", "Beef sausage", 5000), new("cha-cua", "Chả cua", "Crab cake", 5000), new("gio-nac", "Giò nạc", "Lean pork roll", 10000), new("gio-gan", "Giò gân", "Tendon pork roll", 10000)]);
var seedJson = new JsonSerializerOptions(JsonSerializerDefaults.Web);

Menu SeedMenu()
{
    var candidates = new[]
    {
        Path.Combine(app.Environment.ContentRootPath, "data", "menu.json"),
        Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "menu.json"))
    };
    foreach (var path in candidates)
        if (File.Exists(path))
            try { return JsonSerializer.Deserialize<Menu>(File.ReadAllText(path), seedJson) ?? defaultMenu; } catch { }
    return defaultMenu;
}

await app.Services.GetRequiredService<DatabaseStore>().InitializeAsync(SeedMenu());

app.MapGet("/", () => Results.Text("Bun Bo Friday API is running."));
app.MapGet("/api/health", async (DatabaseStore s) => await s.HealthCheckAsync() ? Results.Ok(new { status = "ok", database = "ok" }) : Results.StatusCode(503));
app.MapGet("/api/menu", async (DatabaseStore s) => await s.MenuAsync());
app.MapPut("/api/menu", async (Menu menu, DatabaseStore s) => { await s.SetMenuAsync(menu); return Results.Ok(menu); });
app.MapGet("/api/sessions", async (DatabaseStore s) => (await s.SessionsAsync()).Select(s.PublicView));
app.MapGet("/api/sessions/current", async (DatabaseStore s) => (await s.CurrentAsync()) is { } x ? s.PublicView(x) : null);
app.MapPost("/api/sessions", async (DatabaseStore s) => Results.Ok(await s.CreateSessionAsync()));
app.MapPost("/api/sessions/{id}/open", async (string id, DatabaseStore s) => await s.SetSessionStatusAsync(id, true) ? Results.Ok() : Results.NotFound());
app.MapPost("/api/sessions/{id}/close", async (string id, DatabaseStore s) => await s.SetSessionStatusAsync(id, false) ? Results.Ok() : Results.NotFound());
app.MapGet("/api/sessions/{id}", async (string id, DatabaseStore s) => (await s.SessionAsync(id)) is { } x ? Results.Ok(s.PublicView(x)) : Results.NotFound());
app.MapPost("/api/sessions/{id}/orders", async (string id, OrderInput input, DatabaseStore s) =>
{
    var result = await s.AddOrderAsync(id, input);
    return result is null ? Results.BadRequest(new { message = "Session is closed or order data is invalid." }) : Results.Ok(result);
});
app.MapPut("/api/orders/{id}", async (string id, OrderUpdate input, HttpRequest req, DatabaseStore s) =>
{
    var token = req.Headers["X-Edit-Token"].ToString();
    var admin = req.Headers["X-Admin"].ToString() == "true";
    var result = await s.UpdateOrderAsync(id, input, token, admin);
    return result is null ? Results.NotFound() : Results.Ok(result);
});
app.MapDelete("/api/orders/{id}", async (string id, HttpRequest req, DatabaseStore s) => await s.DeleteOrderAsync(id, req.Headers["X-Admin"] == "true") ? Results.Ok() : Results.NotFound());
app.MapGet("/api/sessions/{id}/sms", async (string id, DatabaseStore s) => (await s.SmsAsync(id)) is { } txt ? Results.Text(txt, "text/plain") : Results.NotFound());

app.Run();

record Item(string Id, string NameVi, string NameEn, int Price);
record Menu(int NoodlePrice, List<Item> Noodles, List<Item> Toppings);
record OrderInput(string Name, string NoodleId, List<string> ToppingIds, string? Note, int? Total, bool LessNoodleMoreVegetables = false);
record OrderUpdate(string Name, string NoodleId, List<string> ToppingIds, string? Note, bool? Paid, int? Total, bool? LessNoodleMoreVegetables = null);
record Order(string Id, string Name, string NoodleId, List<string> ToppingIds, string Note, bool Paid, int Total, string EditToken, DateTime CreatedAt, bool LessNoodleMoreVegetables = false);
record Session(string Id, string Name, DateTime CreatedAt, bool IsOpen, Menu MenuSnapshot, List<Order> Orders);

static class PostgresConnectionString
{
    public static string Normalize(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("postgres" or "postgresql"))
            return value;

        var credentials = uri.UserInfo.Split(':', 2);
        var query = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .ToDictionary(parts => Uri.UnescapeDataString(parts[0]), parts => parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "", StringComparer.OrdinalIgnoreCase);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : "",
            SslMode = SslMode.Require,
            Timeout = 20,
            CommandTimeout = 30,
            MaxPoolSize = 10,
            NoResetOnClose = true,
            ApplicationName = query.GetValueOrDefault("application_name", "bun-bo-friday-api")
        };
        if (query.TryGetValue("sslmode", out var sslMode) && Enum.TryParse<SslMode>(sslMode, true, out var requestedMode))
            builder.SslMode = requestedMode;
        return builder.ConnectionString;
    }
}

sealed class DatabaseStore(NpgsqlDataSource dataSource)
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    readonly SemaphoreSlim writeGate = new(1, 1);
    static string ToJson<T>(T value) => JsonSerializer.Serialize(value, Json);
    static T FromJson<T>(string value) => JsonSerializer.Deserialize<T>(value, Json) ?? throw new InvalidDataException("Invalid JSON stored in the database.");

    public async Task InitializeAsync(Menu initialMenu)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await EnsureObjectAsync(connection, "table", "bbf_current_menu", """
            CREATE TABLE bbf_current_menu (
                id text PRIMARY KEY,
                document text NOT NULL
            )
            """);
        await EnsureObjectAsync(connection, "table", "bbf_sessions", """
            CREATE TABLE bbf_sessions (
                id text PRIMARY KEY,
                name text NOT NULL,
                created_at text NOT NULL,
                is_open integer NOT NULL DEFAULT 0,
                menu_snapshot text NOT NULL
            )
            """);
        await EnsureObjectAsync(connection, "index", "bbf_one_open_session", "CREATE UNIQUE INDEX bbf_one_open_session ON bbf_sessions (is_open) WHERE is_open=1");
        await EnsureObjectAsync(connection, "index", "bbf_sessions_created_at", "CREATE INDEX bbf_sessions_created_at ON bbf_sessions (created_at DESC)");
        await EnsureObjectAsync(connection, "table", "bbf_orders", """
            CREATE TABLE bbf_orders (
                id text PRIMARY KEY,
                session_id text NOT NULL REFERENCES bbf_sessions(id) ON DELETE CASCADE,
                name text NOT NULL,
                noodle_id text NOT NULL,
                topping_ids text NOT NULL DEFAULT '[]',
                note text NOT NULL DEFAULT '',
                paid integer NOT NULL DEFAULT 0,
                total integer NOT NULL CHECK (total >= 30000 AND total % 5000 = 0),
                edit_token text NOT NULL,
                created_at text NOT NULL,
                less_noodle_more_vegetables integer NOT NULL DEFAULT 0
            )
            """);
        await EnsureColumnAsync(connection, "bbf_orders", "less_noodle_more_vegetables", "integer NOT NULL DEFAULT 0");
        await EnsureObjectAsync(connection, "index", "bbf_orders_session_created", "CREATE INDEX bbf_orders_session_created ON bbf_orders (session_id, created_at)");
        await using var seed = new NpgsqlCommand("INSERT INTO bbf_current_menu (id, document) VALUES ('current', $1) ON CONFLICT (id) DO NOTHING", connection);
        seed.Parameters.AddWithValue(ToJson(initialMenu));
        await seed.ExecuteNonQueryAsync();
    }

    static async Task EnsureObjectAsync(NpgsqlConnection connection, string type, string name, string createSql)
    {
        await using var check = new NpgsqlCommand("SELECT 1 FROM sqlite_master WHERE type=$1 AND name=$2 LIMIT 1", connection);
        check.Parameters.AddWithValue(type);
        check.Parameters.AddWithValue(name);
        if (await check.ExecuteScalarAsync() is not null) return;
        await using var create = new NpgsqlCommand(createSql, connection);
        await create.ExecuteNonQueryAsync();
    }

    static async Task EnsureColumnAsync(NpgsqlConnection connection, string table, string column, string definition)
    {
        await using var info = new NpgsqlCommand("SELECT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name=$1 AND column_name=$2)", connection);
        info.Parameters.AddWithValue(table);
        info.Parameters.AddWithValue(column);
        if (Convert.ToBoolean(await info.ExecuteScalarAsync(), CultureInfo.InvariantCulture)) return;
        await using var alter = new NpgsqlCommand($"ALTER TABLE {table} ADD COLUMN IF NOT EXISTS {column} {definition}", connection);
        await alter.ExecuteNonQueryAsync();
    }

    public async Task<bool> HealthCheckAsync()
    {
        await using var command = dataSource.CreateCommand("SELECT 1");
        return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture) == 1;
    }

    public async Task<Menu> MenuAsync()
    {
        await using var command = dataSource.CreateCommand("SELECT document FROM bbf_current_menu WHERE id='current'");
        return FromJson<Menu>((string?)await command.ExecuteScalarAsync() ?? throw new InvalidOperationException("Menu is missing."));
    }

    public async Task SetMenuAsync(Menu menu)
    {
        await writeGate.WaitAsync();
        try
        {
        await using var command = dataSource.CreateCommand("INSERT INTO bbf_current_menu (id, document) VALUES ('current', $1) ON CONFLICT (id) DO UPDATE SET document=excluded.document");
        command.Parameters.AddWithValue(ToJson(menu));
        await command.ExecuteNonQueryAsync();
        }
        finally { writeGate.Release(); }
    }

    public Session PublicView(Session session) => session with { Orders = session.Orders.Select(order => order with { EditToken = "" }).ToList() };

    public async Task<List<Session>> SessionsAsync()
    {
        var sessions = new List<Session>();
        await using var connection = await dataSource.OpenConnectionAsync();
        await using (var command = new NpgsqlCommand("SELECT id, name, created_at, is_open, menu_snapshot FROM bbf_sessions ORDER BY created_at DESC", connection))
        await using (var reader = await command.ExecuteReaderAsync())
            while (await reader.ReadAsync()) sessions.Add(ReadSessionHeader(reader));
        var withOrders = new List<Session>(sessions.Count);
        foreach (var session in sessions)
            withOrders.Add(session with { Orders = await ReadOrdersAsync(connection, session.Id) });
        return withOrders;
    }

    public async Task<Session?> CurrentAsync()
    {
        var sessions = await SessionsAsync();
        return sessions.FirstOrDefault(session => session.IsOpen) ?? sessions.FirstOrDefault();
    }

    public async Task<Session?> SessionAsync(string id)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var session = await ReadSessionHeaderAsync(connection, id);
        return session is null ? null : session with { Orders = await ReadOrdersAsync(connection, id) };
    }

    public async Task<Session> CreateSessionAsync()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var menu = await MenuAsync();
        var session = new Session(Guid.NewGuid().ToString("N"), $"Bún Bò Friday {DateTime.Now:dd/MM/yyyy}", DateTime.UtcNow, false, menu, []);
        await using var command = new NpgsqlCommand("INSERT INTO bbf_sessions (id, name, created_at, is_open, menu_snapshot) VALUES ($1, $2, $3, 0, $4)", connection);
        command.Parameters.AddWithValue(session.Id);
        command.Parameters.AddWithValue(session.Name);
        command.Parameters.AddWithValue(session.CreatedAt.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue(ToJson(menu));
        await command.ExecuteNonQueryAsync();
        return session;
    }

    public async Task<bool> SetSessionStatusAsync(string id, bool open)
    {
        await writeGate.WaitAsync();
        try
        {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        if (open)
        {
            await using var closeOthers = new NpgsqlCommand("UPDATE bbf_sessions SET is_open=0 WHERE is_open=1", connection, transaction);
            await closeOthers.ExecuteNonQueryAsync();
        }
        await using var command = new NpgsqlCommand("UPDATE bbf_sessions SET is_open=$1 WHERE id=$2", connection, transaction);
        command.Parameters.AddWithValue(open ? 1 : 0);
        command.Parameters.AddWithValue(id);
        await command.ExecuteNonQueryAsync();
        await using var exists = new NpgsqlCommand("SELECT is_open FROM bbf_sessions WHERE id=$1", connection, transaction);
        exists.Parameters.AddWithValue(id);
        var value = await exists.ExecuteScalarAsync();
        var updated = value is not null && Convert.ToInt64(value, CultureInfo.InvariantCulture) == (open ? 1 : 0);
        await transaction.CommitAsync();
        return updated;
        }
        finally { writeGate.Release(); }
    }

    public async Task<object?> AddOrderAsync(string sessionId, OrderInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || input.ToppingIds is null) return null;
        await writeGate.WaitAsync();
        try
        {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var session = await ReadSessionHeaderAsync(connection, sessionId, transaction);
        if (session is null || !session.IsOpen || !session.MenuSnapshot.Noodles.Any(item => item.Id == input.NoodleId) || input.ToppingIds.Except(session.MenuSnapshot.Toppings.Select(item => item.Id)).Any()) return null;
        if (input.LessNoodleMoreVegetables && input.NoodleId is not ("bun-to" or "bun-nho")) return null;
        var toppingIds = input.ToppingIds.Distinct().ToList();
        var total = input.Total ?? CalculateTotal(session.MenuSnapshot, toppingIds);
        if (!ValidTotal(total)) return null;
        var order = new Order(Guid.NewGuid().ToString("N"), input.Name.Trim(), input.NoodleId, toppingIds, input.Note?.Trim() ?? "", false, total, Convert.ToHexString(RandomNumberGenerator.GetBytes(24)), DateTime.UtcNow, input.LessNoodleMoreVegetables);
        await InsertOrderAsync(connection, transaction, sessionId, order);
        await transaction.CommitAsync();
        return new { order = order with { EditToken = "" }, editToken = order.EditToken };
        }
        finally { writeGate.Release(); }
    }

    public async Task<Order?> UpdateOrderAsync(string id, OrderUpdate input, string token, bool admin)
    {
        if (input.ToppingIds is null || string.IsNullOrWhiteSpace(input.Name)) return null;
        await writeGate.WaitAsync();
        try
        {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        string? sessionId;
        await using (var find = new NpgsqlCommand("SELECT session_id FROM bbf_orders WHERE id=$1", connection, transaction))
        {
            find.Parameters.AddWithValue(id);
            sessionId = (string?)await find.ExecuteScalarAsync();
        }
        if (sessionId is null) return null;
        var session = await ReadSessionHeaderAsync(connection, sessionId, transaction);
        var old = await ReadOrderAsync(connection, id, transaction, forUpdate: true);
        if (session is null || old is null) return null;
        var submitted = Encoding.UTF8.GetBytes(token);
        var expected = Encoding.UTF8.GetBytes(old.EditToken);
        if (!admin && (!session.IsOpen || submitted.Length != expected.Length || !CryptographicOperations.FixedTimeEquals(expected, submitted))) return null;
        var toppings = input.ToppingIds.Distinct().ToList();
        if (!session.MenuSnapshot.Noodles.Any(item => item.Id == input.NoodleId) || toppings.Except(session.MenuSnapshot.Toppings.Select(item => item.Id)).Any()) return null;
        var lessNoodleMoreVegetables = input.LessNoodleMoreVegetables ?? old.LessNoodleMoreVegetables;
        if (lessNoodleMoreVegetables && input.NoodleId is not ("bun-to" or "bun-nho")) return null;
        var total = input.Total ?? CalculateTotal(session.MenuSnapshot, toppings);
        if (!ValidTotal(total)) return null;
        var updated = old with { Name = input.Name.Trim(), NoodleId = input.NoodleId, ToppingIds = toppings, Note = input.Note?.Trim() ?? "", Paid = admin ? input.Paid ?? old.Paid : old.Paid, Total = total, LessNoodleMoreVegetables = lessNoodleMoreVegetables };
        await using var command = new NpgsqlCommand("UPDATE bbf_orders SET name=$1, noodle_id=$2, topping_ids=$3, note=$4, paid=$5, total=$6, less_noodle_more_vegetables=$7 WHERE id=$8", connection, transaction);
        command.Parameters.AddWithValue(updated.Name);
        command.Parameters.AddWithValue(updated.NoodleId);
        command.Parameters.AddWithValue(ToJson(updated.ToppingIds));
        command.Parameters.AddWithValue(updated.Note);
        command.Parameters.AddWithValue(updated.Paid ? 1 : 0);
        command.Parameters.AddWithValue(updated.Total);
        command.Parameters.AddWithValue(updated.LessNoodleMoreVegetables ? 1 : 0);
        command.Parameters.AddWithValue(id);
        await command.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
        return updated with { EditToken = "" };
        }
        finally { writeGate.Release(); }
    }

    public async Task<bool> DeleteOrderAsync(string id, bool admin)
    {
        if (!admin) return false;
        await writeGate.WaitAsync();
        try
        {
        await using var command = dataSource.CreateCommand("DELETE FROM bbf_orders WHERE id=$1");
        command.Parameters.AddWithValue(id);
        return await command.ExecuteNonQueryAsync() > 0;
        }
        finally { writeGate.Release(); }
    }

    public async Task<string?> SmsAsync(string id)
    {
        var session = await SessionAsync(id);
        if (session is null) return null;
        var divider = "=".PadRight(34, '=');
        var rows = new List<string> { $"BUN BO FRIDAY - {Ascii(session.Name)}", divider };
        foreach (var group in session.Orders.GroupBy(order => (order.NoodleId, order.LessNoodleMoreVegetables)))
        {
            var noodle = session.MenuSnapshot.Noodles.FirstOrDefault(item => item.Id == group.Key.NoodleId);
            if (noodle is not null) rows.Add($"{group.Count()} {Ascii(noodle.NameVi)}{(group.Key.LessNoodleMoreVegetables ? " it bun, nhieu rau" : "")}");
        }

        if (session.Orders.Count > 0) rows.Add("");
        foreach (var group in session.Orders.GroupBy(order => string.Join(',', order.ToppingIds.OrderBy(value => value, StringComparer.Ordinal)) + "|" + order.Total))
        {
            var order = group.First();
            var toppings = string.Join(", ", session.MenuSnapshot.Toppings.Where(item => order.ToppingIds.Contains(item.Id)).Select(item => Ascii(item.NameVi)));
            rows.Add($"{group.Count()} {(!string.IsNullOrEmpty(toppings) ? toppings : "Khong them")} ({SmsAmount(order.Total)})");
            foreach (var person in group.Where(item => !string.IsNullOrWhiteSpace(item.Note))) rows.Add($"  {Ascii(person.Name)}: {Ascii(person.Note)}");
        }

        rows.Add(divider);
        rows.Add(SmsAmount(session.Orders.Sum(order => order.Total)));
        return string.Join("\r\n", rows);
    }

    static string SmsAmount(int amount) => amount % 1000 == 0
        ? $"{amount / 1000}k"
        : amount.ToString("N0", CultureInfo.InvariantCulture) + " VND";

    static Session ReadSessionHeader(NpgsqlDataReader reader) => new(reader.GetString(0), reader.GetString(1), DateTime.Parse(reader.GetString(2), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind), Convert.ToInt64(reader.GetValue(3), CultureInfo.InvariantCulture) != 0, FromJson<Menu>(reader.GetString(4)), []);

    static async Task<Session?> ReadSessionHeaderAsync(NpgsqlConnection connection, string id, NpgsqlTransaction? transaction = null, bool forUpdate = false)
    {
        var sql = "SELECT id, name, created_at, is_open, menu_snapshot FROM bbf_sessions WHERE id=$1";
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue(id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadSessionHeader(reader) : null;
    }

    static async Task<List<Order>> ReadOrdersAsync(NpgsqlConnection connection, string sessionId)
    {
        var orders = new List<Order>();
        await using var command = new NpgsqlCommand("SELECT id, name, noodle_id, topping_ids, note, paid, total, edit_token, created_at, less_noodle_more_vegetables FROM bbf_orders WHERE session_id=$1 ORDER BY created_at", connection);
        command.Parameters.AddWithValue(sessionId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) orders.Add(ReadOrder(reader));
        return orders;
    }

    static async Task<Order?> ReadOrderAsync(NpgsqlConnection connection, string id, NpgsqlTransaction transaction, bool forUpdate = false)
    {
        var sql = "SELECT id, name, noodle_id, topping_ids, note, paid, total, edit_token, created_at, less_noodle_more_vegetables FROM bbf_orders WHERE id=$1";
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue(id);
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadOrder(reader) : null;
    }

    static Order ReadOrder(NpgsqlDataReader reader) => new(reader.GetString(0), reader.GetString(1), reader.GetString(2), FromJson<List<string>>(reader.GetString(3)), reader.GetString(4), Convert.ToInt64(reader.GetValue(5), CultureInfo.InvariantCulture) != 0, Convert.ToInt32(reader.GetValue(6), CultureInfo.InvariantCulture), reader.GetString(7), DateTime.Parse(reader.GetString(8), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind), Convert.ToInt64(reader.GetValue(9), CultureInfo.InvariantCulture) != 0);

    static async Task InsertOrderAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, string sessionId, Order order)
    {
        await using var command = new NpgsqlCommand("INSERT INTO bbf_orders (id, session_id, name, noodle_id, topping_ids, note, paid, total, edit_token, created_at, less_noodle_more_vegetables) VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11)", connection, transaction);
        command.Parameters.AddWithValue(order.Id);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue(order.Name);
        command.Parameters.AddWithValue(order.NoodleId);
        command.Parameters.AddWithValue(ToJson(order.ToppingIds));
        command.Parameters.AddWithValue(order.Note);
        command.Parameters.AddWithValue(order.Paid ? 1 : 0);
        command.Parameters.AddWithValue(order.Total);
        command.Parameters.AddWithValue(order.EditToken);
        command.Parameters.AddWithValue(order.CreatedAt.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue(order.LessNoodleMoreVegetables ? 1 : 0);
        await command.ExecuteNonQueryAsync();
    }

    static int CalculateTotal(Menu menu, List<string> toppingIds) => Math.Max(40000, menu.NoodlePrice + menu.Toppings.Where(item => toppingIds.Contains(item.Id)).Sum(item => item.Price));
    static bool ValidTotal(int total) => total >= 40000 && total % 5000 == 0;

    static string Ascii(string value)
    {
        var normalized = value.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark) continue;
            if (character <= 127) result.Append(character);
        }
        return result.ToString();
    }
}

