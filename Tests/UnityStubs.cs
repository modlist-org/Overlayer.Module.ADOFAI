// The linked module sources mention these types; the tests only need them to compile.
namespace UnityEngine {
    public class Object;

    public enum SystemLanguage { English = 10 }

    public static class Time {
        public static int frameCount => 0;
    }
}

namespace Overlayer.Module.ADOFAI {
    internal static class Core {
        internal static class Logger {
            internal static void Err(string message) => throw new InvalidOperationException(message);
        }
    }
}
