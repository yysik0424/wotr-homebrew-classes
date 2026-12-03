using System;
using System.Collections.Generic;
namespace Golemancer
{
    public sealed class UnknownOnce
    {
        readonly HashSet<string> seen = new HashSet<string>();

        // 같은 유닛의 같은 관측 지점에서도 예외 형식이나 메시지가 바뀌면 한 번 더 기록한다.
        public static string KeyOf(string unitId, string what, Exception ex)
        {
            if (unitId == null) throw new ArgumentNullException("unitId");
            if (string.IsNullOrEmpty(what)) throw new ArgumentException("UnknownOnce.KeyOf: observation name is empty");
            if (ex == null) throw new ArgumentNullException("ex");
            return unitId + "|" + what + "|" + ex.GetType().FullName + "|" + ex.Message;
        }
        // 이 키의 첫 판정 불가면 true(기록할 것), 이후 false.
        public bool First(string key)
        {
            if (key == null) throw new ArgumentNullException("key");
            return seen.Add(key);
        }
    }

    public sealed class RepeatCounter
    {
        readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        public int Total { get; private set; }
        public int Hit(string key)
        {
            if (key == null) throw new ArgumentNullException("key");
            int n; counts.TryGetValue(key, out n); n++; counts[key] = n; Total++;
            return n;
        }
        public int Count(string key) { int n; return key != null && counts.TryGetValue(key, out n) ? n : 0; }
    }
    public static class RepeatLog
    {
        public static bool ShouldLog(int count) { if (count < 1) throw new ArgumentOutOfRangeException("count"); return (count & (count - 1)) == 0; }
        public static string Text(string what, int count) { return count == 1 ? what : what + " (repeated " + count + " times)"; }
    }
}
