1. Open **MySQL 8.0 Command Line Client** and type your `root` password.
2. Run:
   ```sql
   CREATE DATABASE IF NOT EXISTS medsys_db;
   ```
   Match your database name and MySQL password in appsettings.Development.json (or User Secrets):
```json
   {
   "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=medsys_db;User Id=root;Password=YOUR_PASSWORD;"
  }
}
```
In Visual Studio Terminal, run:

```bash
dotnet restore
dotnet ef database update
dotnet run
```
(Or press Ctrl + F5 in Visual Studio.)
