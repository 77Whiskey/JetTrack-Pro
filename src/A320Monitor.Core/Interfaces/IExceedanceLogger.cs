using A320Monitor.Core.Models;

namespace A320Monitor.Core.Interfaces;

public interface IExceedanceLogger
{
    void LogExceedance(ExceedanceEvent exceedance);
}
