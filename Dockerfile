FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY backend/BunBoFriday.Api/BunBoFriday.Api.csproj backend/BunBoFriday.Api/
RUN dotnet restore backend/BunBoFriday.Api/BunBoFriday.Api.csproj
COPY backend/BunBoFriday.Api/ backend/BunBoFriday.Api/
RUN dotnet publish backend/BunBoFriday.Api/BunBoFriday.Api.csproj -c Release -o /publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /publish/ .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
VOLUME ["/app/data"]
ENTRYPOINT ["dotnet", "BunBoFriday.Api.dll"]
