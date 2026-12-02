dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
dotnet restore
dotnet ef database update
dotnet run -- seed-admin