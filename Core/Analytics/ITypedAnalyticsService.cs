namespace ThirdPartyService.Core.Analytics
{
    using System.Collections.Generic;

    /// <summary>
    /// An event whose parameters keep their type, for analytics backends that store numbers apart
    /// from text (Firebase: int_value / double_value / string_value). Values are normalised by
    /// <see cref="AnalyticsParameters.Normalize"/>: whole numbers and bools become integers,
    /// float and double stay doubles, anything else is sent as its text.
    /// </summary>
    public interface ITypedAnalyticsService
    {
        void SendEvent(string eventName, IReadOnlyDictionary<string, object> eventParams);
    }
}
