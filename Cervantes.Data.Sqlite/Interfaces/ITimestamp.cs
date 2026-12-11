using System;

namespace Cervantes.Data.Sqlite.Interfaces;

public interface ITimestamp
{
    DateTime InsertTimestamp { get; set; }
    DateTime? UpdateTimestamp { get; set; }
}
