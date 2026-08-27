using System;

// A minimal stand-in for the parts of NUnit the Riftborn tests use.
//
// The same test files run under Unity's Test Runner (real NUnit) and under this console
// harness (this shim). Keeping one copy of the tests means the CI gate and the editor gate
// can never disagree about what passes.
//
// Only the assertions the tests actually use are implemented. If a test needs something
// richer, add it here rather than forking the tests.
namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public sealed class TestFixtureAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class TestAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class SetUpAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public sealed class TearDownAttribute : Attribute
    {
    }

    public sealed class AssertionException : Exception
    {
        public AssertionException(string message)
            : base(message)
        {
        }
    }

    public static class Assert
    {
        public static void IsTrue(bool condition, string message = null)
        {
            if (!condition)
            {
                Fail(message ?? "Expected true but was false.");
            }
        }

        public static void IsFalse(bool condition, string message = null)
        {
            if (condition)
            {
                Fail(message ?? "Expected false but was true.");
            }
        }

        public static void IsNull(object value, string message = null)
        {
            if (value != null)
            {
                Fail(message ?? "Expected null but was " + value + ".");
            }
        }

        public static void IsNotNull(object value, string message = null)
        {
            if (value == null)
            {
                Fail(message ?? "Expected a value but was null.");
            }
        }

        public static void AreEqual(int expected, int actual, string message = null)
        {
            if (expected != actual)
            {
                Fail(Describe(expected, actual, message));
            }
        }

        public static void AreEqual(string expected, string actual, string message = null)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                Fail(Describe(expected, actual, message));
            }
        }

        public static void AreEqual(object expected, object actual, string message = null)
        {
            if (!Equals(expected, actual))
            {
                Fail(Describe(expected, actual, message));
            }
        }

        public static void AreEqual(double expected, double actual, double tolerance, string message = null)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                Fail(Describe(expected, actual, message) + " (tolerance " + tolerance + ")");
            }
        }

        public static void AreNotEqual(object expected, object actual, string message = null)
        {
            if (Equals(expected, actual))
            {
                Fail(message ?? "Expected values to differ, both were " + actual + ".");
            }
        }

        public static void Greater(double actual, double threshold, string message = null)
        {
            if (!(actual > threshold))
            {
                Fail(message ?? ("Expected " + actual + " > " + threshold + "."));
            }
        }

        public static void GreaterOrEqual(double actual, double threshold, string message = null)
        {
            if (!(actual >= threshold))
            {
                Fail(message ?? ("Expected " + actual + " >= " + threshold + "."));
            }
        }

        public static void Less(double actual, double threshold, string message = null)
        {
            if (!(actual < threshold))
            {
                Fail(message ?? ("Expected " + actual + " < " + threshold + "."));
            }
        }

        public static void LessOrEqual(double actual, double threshold, string message = null)
        {
            if (!(actual <= threshold))
            {
                Fail(message ?? ("Expected " + actual + " <= " + threshold + "."));
            }
        }

        public static void Fail(string message = null)
        {
            throw new AssertionException(message ?? "Assertion failed.");
        }

        private static string Describe(object expected, object actual, string message)
        {
            string prefix = string.IsNullOrEmpty(message) ? string.Empty : message + " ";
            return prefix + "Expected <" + expected + "> but was <" + actual + ">.";
        }
    }
}
