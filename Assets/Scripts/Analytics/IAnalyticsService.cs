using System.Collections.Generic;

namespace PocketMatch.Analytics
{
    public interface IAnalyticsService
    {
        void LogEvent(string eventName, Dictionary<string, object> parameters = null);
    }
}
