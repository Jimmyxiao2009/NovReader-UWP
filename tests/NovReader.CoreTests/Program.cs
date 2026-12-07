using System;
using System.Collections.Generic;
using System.Text;
using NovReader.Services.Legado;
using NovReader.Tests;

namespace NovReader.Tests
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var tests = new List<TestCase>();
            tests.AddRange(LegadoRuleTests.Cases());
            tests.AddRange(LegadoEngineTests.Cases());
            tests.AddRange(MegaPrivacyTests.Cases());
            return TestSuite.Run(tests);
        }
    }
}
