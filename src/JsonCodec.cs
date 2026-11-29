using System.Web.Script.Serialization;

namespace ArcTimers
{
    internal static class JsonCodec
    {
        public static JavaScriptSerializer CreateSerializer()
        {
            return new JavaScriptSerializer
            {
                MaxJsonLength = 8 * 1024 * 1024,
                RecursionLimit = 100
            };
        }

        public static string Serialize(object value)
        {
            return CreateSerializer().Serialize(value);
        }

        public static T Deserialize<T>(string json)
        {
            return CreateSerializer().Deserialize<T>(json);
        }
    }
}
