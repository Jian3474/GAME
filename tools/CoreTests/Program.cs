using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using NUnit.Framework;

namespace Riftborn.CoreTests
{
    /// <summary>
    /// Reflection-based runner for the shared test fixtures.
    /// Zero external packages on purpose: the CI gate must never fail because a NuGet
    /// restore could not reach the network.
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            bool verbose = Array.IndexOf(args, "--verbose") >= 0;

            if (Array.IndexOf(args, "--balance") >= 0)
            {
                BalanceProbe.Run(verbose: verbose);
                return 0;
            }

            var fixtures = new List<Type>();
            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                if (type.GetCustomAttribute<TestFixtureAttribute>() != null)
                {
                    fixtures.Add(type);
                }
            }

            fixtures.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));

            int passed = 0;
            var failures = new List<string>();
            var stopwatch = Stopwatch.StartNew();

            Console.WriteLine("RIFTBORN — Core test suite");
            Console.WriteLine(new string('-', 60));

            foreach (Type fixture in fixtures)
            {
                MethodInfo setUp = FindMethod<SetUpAttribute>(fixture);
                MethodInfo tearDown = FindMethod<TearDownAttribute>(fixture);

                var tests = new List<MethodInfo>();
                foreach (MethodInfo method in fixture.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (method.GetCustomAttribute<TestAttribute>() != null)
                    {
                        tests.Add(method);
                    }
                }

                if (tests.Count == 0)
                {
                    continue;
                }

                tests.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
                Console.WriteLine();
                Console.WriteLine(fixture.Name);

                foreach (MethodInfo test in tests)
                {
                    string label = "  " + test.Name;
                    try
                    {
                        object instance = Activator.CreateInstance(fixture);
                        setUp?.Invoke(instance, null);
                        try
                        {
                            test.Invoke(instance, null);
                        }
                        finally
                        {
                            tearDown?.Invoke(instance, null);
                        }

                        passed++;
                        Console.WriteLine(label.PadRight(58) + "ok");
                    }
                    catch (Exception exception)
                    {
                        Exception inner = exception is TargetInvocationException invocation && invocation.InnerException != null
                            ? invocation.InnerException
                            : exception;

                        failures.Add(fixture.Name + "." + test.Name + ": " + inner.Message);
                        Console.WriteLine(label.PadRight(58) + "FAILED");
                        Console.WriteLine("      " + inner.Message);

                        if (verbose)
                        {
                            Console.WriteLine(inner.StackTrace);
                        }
                    }
                }
            }

            stopwatch.Stop();

            Console.WriteLine();
            Console.WriteLine(new string('-', 60));
            Console.WriteLine(
                passed + " passed, " + failures.Count + " failed in " +
                stopwatch.ElapsedMilliseconds + " ms");

            if (failures.Count > 0)
            {
                Console.WriteLine();
                Console.WriteLine("Failures:");
                foreach (string failure in failures)
                {
                    Console.WriteLine("  - " + failure);
                }

                return 1;
            }

            return 0;
        }

        private static MethodInfo FindMethod<TAttribute>(Type type)
            where TAttribute : Attribute
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.GetCustomAttribute<TAttribute>() != null)
                {
                    return method;
                }
            }

            return null;
        }
    }
}
