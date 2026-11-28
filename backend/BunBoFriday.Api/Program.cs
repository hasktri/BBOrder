using System.Security.Cryptography;
using System.Globalization;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
var allowedOrigins = builder.Configuration["CORS_ALLOWED_ORIGINS"]?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? ["http://localhost:5173", "http://localhost:5174"];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddSingleton<JsonStore>();
var app = builder.Build();
app.UseCors();
app.MapGet("/", () => Results.Text("Bun Bo Friday API is running."));
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/api/menu", (JsonStore s) => s.Menu());
app.MapPut("/api/menu", async (Menu menu, JsonStore s) => { await s.SetMenu(menu); return Results.Ok(menu); });
app.MapGet("/api/sessions", (JsonStore s) => s.Sessions().Select(s.PublicView));
app.MapGet("/api/sessions/current", (JsonStore s) => s.Current() is { } x ? s.PublicView(x) : null);
app.MapPost("/api/sessions", async (JsonStore s) => Results.Ok(await s.CreateSession()));
app.MapPost("/api/sessions/{id}/open", async (string id, JsonStore s) => await s.SetSessionStatus(id, true) ? Results.Ok() : Results.NotFound());
app.MapPost("/api/sessions/{id}/close", async (string id, JsonStore s) => await s.SetSessionStatus(id, false) ? Results.Ok() : Results.NotFound());
app.MapGet("/api/sessions/{id}", (string id, JsonStore s) => s.Session(id) is { } x ? Results.Ok(s.PublicView(x)) : Results.NotFound());
app.MapPost("/api/sessions/{id}/orders", async (string id, OrderInput input, JsonStore s) => {
    var result = await s.AddOrder(id, input);
    return result is null ? Results.BadRequest(new { message="Session is closed or order data is invalid." }) : Results.Ok(result);
});
app.MapPut("/api/orders/{id}", async (string id, OrderUpdate input, HttpRequest req, JsonStore s) => {
    var token = req.Headers["X-Edit-Token"].ToString(); var admin = req.Headers["X-Admin"].ToString() == "true";
    var result = await s.UpdateOrder(id, input, token, admin); return result is null ? Results.NotFound() : Results.Ok(result);
});
app.MapDelete("/api/orders/{id}", async (string id, HttpRequest req, JsonStore s) => await s.DeleteOrder(id, req.Headers["X-Admin"] == "true") ? Results.Ok() : Results.NotFound());
app.MapGet("/api/sessions/{id}/sms", (string id, JsonStore s) => s.Sms(id) is { } txt ? Results.Text(txt, "text/plain") : Results.NotFound());
app.Run();

record Item(string Id, string NameVi, string NameEn, int Price);
record Menu(int NoodlePrice, List<Item> Noodles, List<Item> Toppings);
record OrderInput(string Name, string NoodleId, List<string> ToppingIds, string? Note, int? Total);
record OrderUpdate(string Name, string NoodleId, List<string> ToppingIds, string? Note, bool? Paid, int? Total);
record Order(string Id, string Name, string NoodleId, List<string> ToppingIds, string Note, bool Paid, int Total, string EditToken, DateTime CreatedAt);
record Session(string Id, string Name, DateTime CreatedAt, bool IsOpen, Menu MenuSnapshot, List<Order> Orders);

sealed class JsonStore {
    readonly string root; readonly SemaphoreSlim gate = new(1,1); readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web) { WriteIndented=true };
    Menu defaults = new(30000,
        new(){new("bun-to","Bún to","Large noodles",0),new("bun-nho","Bún nhỏ","Small noodles",0),new("mi-1","Mì 1 gói","1 pack noodles",0),new("mi-15","Mì 1,5 gói","1.5 pack noodles",0),new("mi-2","Mì 2 gói","2 packs noodles",0)},
        new(){new("tai","Tái","Rare beef",5000),new("nam","Nạm","Brisket",5000),new("gan","Gân","Tendon",5000),new("cha-bo","Chả bò","Beef sausage",5000),new("cha-cua","Chả cua","Crab cake",5000),new("gio-nac","Giò nạc","Lean pork roll",10000),new("gio-gan","Giò gân","Tendon pork roll",10000)});
    public JsonStore(IWebHostEnvironment env) { root=Path.Combine(env.ContentRootPath,"data"); Directory.CreateDirectory(root); var saved=Path.Combine(root,"menu.json"); var shipped=Path.GetFullPath(Path.Combine(env.ContentRootPath,"..","..","menu.json")); if(File.Exists(saved)) try { defaults=Read<Menu>(saved) ?? defaults; } catch {} else { if(File.Exists(shipped)) try { defaults=Read<Menu>(shipped) ?? defaults; } catch {} Write(saved,defaults); } }
    T? Read<T>(string p) => JsonSerializer.Deserialize<T>(File.ReadAllText(p),json);
    void Write<T>(string p,T value) { var tmp=p+".tmp"; File.WriteAllText(tmp,JsonSerializer.Serialize(value,json),new UTF8Encoding(false)); if(File.Exists(p)) { Directory.CreateDirectory(Path.Combine(root,"backups")); File.Copy(p,Path.Combine(root,"backups",Path.GetFileNameWithoutExtension(p)+"-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+".json"),true); File.Replace(tmp,p,null,true); } else File.Move(tmp,p); }
    string PathFor(string id)=>Path.Combine(root,"sessions",id+".json");
    static int NormalizeOrderTotal(int total)=>Math.Max(30000,(int)Math.Round(total/5000d,MidpointRounding.AwayFromZero)*5000);
    static Session NormalizeSession(Session session)=>session with{Orders=session.Orders.Select(o=>o with{Total=NormalizeOrderTotal(o.Total)}).ToList()};
    public Menu Menu()=>defaults;
    public Session PublicView(Session s)=>s with { Orders=s.Orders.Select(o=>o with{EditToken=""}).ToList() };
    public async Task SetMenu(Menu m) { await gate.WaitAsync(); try { defaults=m; Write(Path.Combine(root,"menu.json"),m); } finally { gate.Release(); } }
    public List<Session> Sessions()=>Directory.Exists(Path.Combine(root,"sessions")) ? Directory.GetFiles(Path.Combine(root,"sessions"),"*.json").Select(f=>Read<Session>(f)!).Where(x=>x!=null).Select(NormalizeSession).OrderByDescending(x=>x.CreatedAt).ToList() : new();
    public Session? Current()=>Sessions().FirstOrDefault(x=>x.IsOpen) ?? Sessions().FirstOrDefault();
    public Session? Session(string id)=>File.Exists(PathFor(id))?NormalizeSession(Read<Session>(PathFor(id))!):null;
    public async Task<Session> CreateSession(){await gate.WaitAsync();try{var x=new Session(Guid.NewGuid().ToString("N"),$"Bún Bò Friday {DateTime.Now:dd/MM/yyyy}",DateTime.UtcNow,false,defaults,new());Directory.CreateDirectory(Path.Combine(root,"sessions"));Write(PathFor(x.Id),x);return x;}finally{gate.Release();}}
    public async Task<bool> SetSessionStatus(string id,bool open){await gate.WaitAsync();try{var x=Session(id);if(x==null)return false;if(open)foreach(var old in Sessions().Where(y=>y.IsOpen))Write(PathFor(old.Id),old with{IsOpen=false});Write(PathFor(id),x with{IsOpen=open});return true;}finally{gate.Release();}}
    int Calc(Session s,string noodle,List<string> tops)=>s.MenuSnapshot.NoodlePrice+s.MenuSnapshot.Toppings.Where(t=>tops.Contains(t.Id)).Sum(t=>t.Price);
    static bool ValidOrderTotal(int total)=>total>=30000&&total%5000==0;
    public async Task<object?> AddOrder(string id,OrderInput input){await gate.WaitAsync();try{var s=Session(id);if(s==null||!s.IsOpen||string.IsNullOrWhiteSpace(input.Name)||!s.MenuSnapshot.Noodles.Any(n=>n.Id==input.NoodleId)||input.ToppingIds.Except(s.MenuSnapshot.Toppings.Select(t=>t.Id)).Any())return null;var tops=input.ToppingIds.Distinct().ToList();var total=input.Total??Calc(s,input.NoodleId,tops);if(!ValidOrderTotal(total))return null;var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));var o=new Order(Guid.NewGuid().ToString("N"),input.Name.Trim(),input.NoodleId,tops,input.Note?.Trim()??"",false,total,token,DateTime.UtcNow);Write(PathFor(id),s with{Orders=s.Orders.Append(o).ToList()});return new{order=o with{EditToken=""},editToken=token};}finally{gate.Release();}}
    public async Task<Order?> UpdateOrder(string id,OrderUpdate input,string token,bool admin){await gate.WaitAsync();try{foreach(var s in Sessions()){var idx=s.Orders.FindIndex(x=>x.Id==id);if(idx<0)continue;var o=s.Orders[idx];var submitted=Encoding.UTF8.GetBytes(token);var expected=Encoding.UTF8.GetBytes(o.EditToken);if(!admin&&(!s.IsOpen||submitted.Length!=expected.Length||!CryptographicOperations.FixedTimeEquals(expected,submitted)))return null;
        var noodle=input.NoodleId;var tops=input.ToppingIds.Distinct().ToList();if(!s.MenuSnapshot.Noodles.Any(n=>n.Id==noodle)||tops.Except(s.MenuSnapshot.Toppings.Select(t=>t.Id)).Any())return null;
        var total=input.Total??Calc(s,noodle,tops);if(!ValidOrderTotal(total))return null;var updated=o with{Name=input.Name.Trim(),NoodleId=noodle,ToppingIds=tops,Note=input.Note?.Trim()??"",Paid=admin?(input.Paid??o.Paid):o.Paid,Total=total};var orders=s.Orders.ToList();orders[idx]=updated;Write(PathFor(s.Id),s with{Orders=orders});return updated with{EditToken=""};}return null;}finally{gate.Release();}}
    public async Task<bool> DeleteOrder(string id,bool admin){if(!admin)return false;await gate.WaitAsync();try{foreach(var s in Sessions()){if(!s.Orders.Any(x=>x.Id==id))continue;Write(PathFor(s.Id),s with{Orders=s.Orders.Where(x=>x.Id!=id).ToList()});return true;}return false;}finally{gate.Release();}}
    static string Ascii(string value){var normalized=value.Replace('đ','d').Replace('Đ','D').Normalize(NormalizationForm.FormD);var result=new StringBuilder(normalized.Length);foreach(var c in normalized){var category=CharUnicodeInfo.GetUnicodeCategory(c);if(category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark)continue;if(c<=127)result.Append(c);}return result.ToString();}
    public string? Sms(string id){var s=Session(id);if(s==null)return null;var rows=new List<string>{$"BUN BO FRIDAY - {Ascii(s.Name)}","=".PadRight(34,'=')};foreach(var g in s.Orders.GroupBy(o=>o.NoodleId+"|"+string.Join(',',o.ToppingIds.OrderBy(t=>t))+"|"+o.Total)){var o=g.First();var n=s.MenuSnapshot.Noodles.First(x=>x.Id==o.NoodleId);var toppings=string.Join(", ",s.MenuSnapshot.Toppings.Where(x=>o.ToppingIds.Contains(x.Id)).Select(x=>Ascii(x.NameVi)));rows.Add($"{g.Count()}x {Ascii(n.NameVi)}{(toppings.Length>0?" + "+toppings:"")} @ {o.Total.ToString("N0",CultureInfo.InvariantCulture)} VND");foreach(var one in g.Where(x=>x.Note.Length>0))rows.Add($"  {Ascii(one.Name)}: {Ascii(one.Note)}");}rows.Add("=".PadRight(34,'='));rows.Add($"TOTAL: {s.Orders.Sum(x=>x.Total).ToString("N0",CultureInfo.InvariantCulture)} VND");return string.Join("\r\n",rows);}
}
