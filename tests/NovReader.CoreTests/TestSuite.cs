using System;
using System.Collections.Generic;

namespace NovReader.Tests
{
    public sealed class TestCase
    {
        public readonly string Suite;
        public readonly string Name;
        public readonly Action Body;
        public TestCase(string suite, string name, Action body) { Suite = suite; Name = name; Body = body; }
    }

    public static class TestSuite
    {
        public static int Run(IEnumerable<TestCase> tests)
        {
            int passed = 0;
            int failed = 0;
            string currentSuite = null;
            foreach (var test in tests)
            {
                if (test.Suite != currentSuite)
                {
                    currentSuite = test.Suite;
                    Console.WriteLine("── " + currentSuite + " ──");
                }
                try
                {
                    test.Body();
                    passed++;
                    Console.WriteLine("  PASS  " + test.Name);
                }
                catch (Exception exception)
                {
                    failed++;
                    Console.WriteLine("  FAIL  " + test.Name + " -> " + exception.Message);
                }
            }
            Console.WriteLine("通过 " + passed + " / " + (passed + failed));
            return failed == 0 ? 0 : 1;
        }

        public static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException(message + ": 期望 <" + expected + "> 实际 <" + actual + ">");
        }

        public static void EqualInt(int expected, int actual, string message)
        {
            Equal(expected, actual, message);
        }

        public static void Contains(string text, string value, string message)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(value, StringComparison.Ordinal) < 0)
                throw new InvalidOperationException(message);
        }

        public static void NotContains(string text, string value, string message)
        {
            if (!string.IsNullOrEmpty(text) && text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
                throw new InvalidOperationException(message);
        }

        public static T Throws<T>(Action action, string message) where T : Exception
        {
            try { action(); }
            catch (T exception) { return exception; }
            throw new InvalidOperationException(message);
        }
    }
}
