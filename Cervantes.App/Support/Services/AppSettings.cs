using NRS.Data.Sqlite.Interfaces;
using Cervantes.Data.Support.Constants;

namespace Cervantes.App.Support.Services;

public class AppSettings : IDbSettings
{
    public string ConnectionString => DatabaseConstants.DB_CONNECTION_STRING;
}
