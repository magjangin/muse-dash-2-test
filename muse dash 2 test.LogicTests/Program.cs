using System.Reflection;

namespace muse_dash_2_test.LogicTests
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            string[] filters = args
                .Where(arg => !string.IsNullOrWhiteSpace(arg))
                .ToArray();
            var tests = DiscoverTests(filters);

            if (tests.Count == 0)
            {
                Console.WriteLine(filters.Length == 0
                    ? "[ERROR] 실행할 테스트를 찾지 못했습니다."
                    : $"[ERROR] 필터 '{string.Join(", ", filters)}'에 해당하는 테스트가 없습니다.");
                return 1;
            }

            var failures = new List<string>();

            foreach (var (name, run) in tests)
            {
                try
                {
                    run();
                    Console.WriteLine($"[PASS] {name}");
                }
                catch (TargetInvocationException ex) when (ex.InnerException is not null)
                {
                    failures.Add($"{name}: {ex.InnerException.Message}");
                    Console.WriteLine($"[FAIL] {name} - {ex.InnerException.Message}");
                    if (ex.InnerException is not AssertionException && !string.IsNullOrEmpty(ex.InnerException.StackTrace))
                    {
                        Console.WriteLine(ex.InnerException.StackTrace);
                    }
                }
                catch (Exception ex)
                {
                    failures.Add($"{name}: {ex.Message}");
                    Console.WriteLine($"[FAIL] {name} - {ex.Message}");
                    if (ex is not AssertionException && !string.IsNullOrEmpty(ex.StackTrace))
                    {
                        Console.WriteLine(ex.StackTrace);
                    }
                }
            }

            Console.WriteLine();
            Console.WriteLine($"총 {tests.Count}개 테스트, 실패 {failures.Count}개");

            if (failures.Count == 0)
            {
                return 0;
            }

            Console.WriteLine();
            foreach (var failure in failures)
            {
                Console.WriteLine($" - {failure}");
            }

            return 1;
        }

        // 이름이 "Tests"로 끝나는 타입의 public static void 메서드를 테스트로 간주합니다.
        // (테스트를 추가할 때 목록을 따로 갱신할 필요가 없도록)
        private static List<(string Name, Action Run)> DiscoverTests(string[] filters)
        {
            var discovered = new List<(string, Action)>();

            var types = Assembly.GetExecutingAssembly()
                .GetTypes()
                .Where(type => type.IsClass && type.Name.EndsWith("Tests", StringComparison.Ordinal))
                .OrderBy(type => type.Name, StringComparer.Ordinal);

            foreach (var type in types)
            {
                var allCandidateMethods = type
                    .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(method => !method.IsSpecialName)
                    .OrderBy(method => method.MetadataToken);

                foreach (var candidate in allCandidateMethods)
                {
                    if (!candidate.IsStatic)
                    {
                        if (candidate.IsPublic)
                        {
                            throw new InvalidOperationException(
                                $"[ERROR] 테스트 메서드 '{type.Name}.{candidate.Name}'가 static이 아닙니다. 테스트 클래스의 메서드는 static으로 작성하세요.");
                        }
                        continue;
                    }

                    int paramCount = candidate.GetParameters().Length;

                    // public static void Foo(int)처럼 매개변수 있는 메서드를 테스트로 잘못 작성했을 때도
                    // 조용히 건너뛰어지지 않도록 즉시 실패로 잡습니다(헬퍼는 private/internal로 작성).
                    if (candidate.IsPublic && paramCount > 0)
                    {
                        throw new InvalidOperationException(
                            $"[ERROR] 테스트 메서드 '{type.Name}.{candidate.Name}'에 매개변수({paramCount}개)가 있습니다. 테스트는 매개변수 없이 작성하고, 헬퍼는 private/internal로 지정하세요.");
                    }
                    if (paramCount > 0)
                    {
                        continue;
                    }

                    // internal static void Test()나 public static Task Test()를 실수로 작성했을 때
                    // 조용히 건너뛰어지지 않도록(private 헬퍼만 예외) 잘못된 시그니처를 즉시 실패로 잡습니다.
                    if (candidate.IsPublic && candidate.ReturnType != typeof(void))
                    {
                        throw new InvalidOperationException(
                            $"[ERROR] 테스트 메서드 '{type.Name}.{candidate.Name}'의 반환형이 void가 아닙니다({candidate.ReturnType.Name}).");
                    }
                    if (candidate.IsAssembly && candidate.ReturnType == typeof(void))
                    {
                        throw new InvalidOperationException(
                            $"[ERROR] 테스트 후보 메서드 '{type.Name}.{candidate.Name}'이 internal입니다. 실행 대상이면 public으로, 헬퍼면 private으로 지정하세요.");
                    }
                    if (!candidate.IsPublic || candidate.ReturnType != typeof(void))
                    {
                        continue;
                    }

                    string name = $"{type.Name}.{candidate.Name}";
                    if (filters.Length > 0 && !filters.Any(f => name.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        continue;
                    }

                    var target = candidate;
                    discovered.Add((name, () => target.Invoke(null, null)));
                }
            }

            return discovered;
        }
    }
}
