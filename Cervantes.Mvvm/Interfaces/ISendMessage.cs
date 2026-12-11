using System.Threading.Tasks;

namespace Cervantes.Mvvm.Interfaces;

public interface ISendMessage
{
    Task SendMessage(object parent, string message, object? data = null);
}
