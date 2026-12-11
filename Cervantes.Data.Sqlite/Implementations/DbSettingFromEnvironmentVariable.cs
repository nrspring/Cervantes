using Cervantes.Data.Sqlite.Interfaces;
using System;

namespace Cervantes.Data.Sqlite.Implementations;

public class DbSettingFromEnvironmentVariable(string environmentVariableName) : IDbSettings
{
    public string ConnectionString => Environment.GetEnvironmentVariable(environmentVariableName)
        ?? throw new InvalidOperationException($"Environment variable '{environmentVariableName}' is not set or empty.");
}
