# Sql Server Migrations

Perform these commands in the /src directory of this repository.

## Add migration

```
dotnet ef migrations add <NAME> --verbose --context AppDbContext --project Infrastructure.SqlServer --startup-project Infrastructure.SqlServer --output-dir Migrations
```

## Update database

```
dotnet ef database update --context AppDbContext --project Infrastructure.SqlServer
```

## Remove migration

```
dotnet ef migrations remove --verbose --context AppDbContext --project Infrastructure.SqlServer --startup-project Infrastructure.SqlServer
```