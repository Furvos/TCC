using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace Xunit
{
    [AttributeUsage(AttributeTargets.Method)]
    public class FactAttribute : Attribute
    {
        public string? Skip { get; set; }
        public string? DisplayName { get; set; }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TheoryAttribute : FactAttribute { }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class InlineDataAttribute : Attribute
    {
        public InlineDataAttribute(params object?[] data) => Data = data;
        public object?[] Data { get; }
    }

    public sealed class XunitException : Exception
    {
        public XunitException(string message) : base(message) { }
    }

    public static class Assert
    {
        public static void True(bool condition, string? message = null)
        {
            if (!condition) throw new XunitException(message ?? "Esperado true.");
        }

        public static void False(bool condition, string? message = null)
        {
            if (condition) throw new XunitException(message ?? "Esperado false.");
        }

        public static void Equal<T>(T[] expected, T[] actual)
        {
            if (!expected.SequenceEqual(actual)) throw new XunitException("Arrays diferentes.");
        }

        public static void Equal<T>(T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new XunitException($"Esperado: {expected}\nObtido:   {actual}");
        }

        public static void Equal(double expected, double actual, int precision)
        {
            if (Math.Round(expected - actual, precision) != 0)
                throw new XunitException($"Esperado: {expected}\nObtido:   {actual} (precisão {precision})");
        }

        public static void Equal<T>(IEnumerable<T> expected, IEnumerable<T> actual)
        {
            if (!expected.SequenceEqual(actual)) throw new XunitException("Sequências diferentes.");
        }

        public static void NotEqual<T>(IEnumerable<T> expected, IEnumerable<T> actual)
        {
            if (expected.SequenceEqual(actual)) throw new XunitException("Sequências iguais.");
        }

        public static T Single<T>(IEnumerable<T> items)
        {
            var list = items.ToList();
            if (list.Count != 1) throw new XunitException($"Esperado 1 item, obtidos {list.Count}.");
            return list[0];
        }

        public static void NotNull(object? value)
        {
            if (value == null) throw new XunitException("Esperado não nulo.");
        }

        public static void Null(object? value)
        {
            if (value != null) throw new XunitException("Esperado nulo.");
        }

        public static void InRange<T>(T actual, T low, T high) where T : IComparable<T>
        {
            if (actual.CompareTo(low) < 0 || actual.CompareTo(high) > 0)
                throw new XunitException($"{actual} fora de [{low}, {high}].");
        }

        public static T Throws<T>(Action action) where T : Exception
        {
            try
            {
                action();
            }
            catch (T ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                throw new XunitException($"Esperada {typeof(T).Name}, lançada {ex.GetType().Name}.");
            }
            throw new XunitException($"Esperada {typeof(T).Name}, nada lançado.");
        }
    }

    /// <summary>Runner: executa todos os [Fact]/[Theory] públicos do assembly e devolve o código de saída.</summary>
    public static class ShimRunner
    {
        public static int Run(Assembly assembly, string[] args)
        {
            string? filter = args.Length > 0 ? args[0] : null;
            int passed = 0, failed = 0, skipped = 0;
            var total = Stopwatch.StartNew();
            foreach (var type in assembly.GetTypes().Where(t => t.IsClass && t.IsPublic).OrderBy(t => t.FullName))
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance).OrderBy(m => m.Name))
            {
                var fact = method.GetCustomAttribute<FactAttribute>();
                if (fact == null) continue;
                string name = $"{type.Name}.{method.Name}";
                if (filter != null && !name.Contains(filter)) continue;
                if (fact.Skip != null)
                {
                    skipped++;
                    Console.WriteLine($"[PULADO] {name}: {fact.Skip}");
                    continue;
                }

                var cases = fact is TheoryAttribute
                    ? method.GetCustomAttributes<InlineDataAttribute>().Select(d => d.Data).ToList()
                    : new List<object?[]> { Array.Empty<object?>() };
                foreach (var data in cases)
                {
                    string caseName = data.Length == 0 ? name : $"{name}({string.Join(", ", data)})";
                    var sw = Stopwatch.StartNew();
                    try
                    {
                        object instance = Activator.CreateInstance(type)!;
                        var parameters = method.GetParameters();
                        var converted = data.Select((v, i) => v == null ? null : Convert.ChangeType(v, parameters[i].ParameterType)).ToArray();
                        method.Invoke(instance, converted);
                        passed++;
                        Console.WriteLine($"[OK]     {caseName} ({sw.ElapsedMilliseconds} ms)");
                    }
                    catch (TargetInvocationException ex)
                    {
                        failed++;
                        Console.WriteLine($"[FALHOU] {caseName}\n         {ex.InnerException?.Message.Replace("\n", "\n         ")}");
                    }
                }
            }
            Console.WriteLine($"\nTotal: {passed + failed} | aprovados: {passed} | falhas: {failed} | pulados: {skipped} | {total.Elapsed.TotalSeconds:F1} s");
            return failed == 0 ? 0 : 1;
        }
    }
}
