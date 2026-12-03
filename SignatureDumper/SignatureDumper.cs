using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace SignatureDumper
{
    public class TypeSignatureInfo
    {
        public string Namespace { get; set; }
        public string Name { get; set; }
        public string RawTypeName { get; set; }
        public string FullName { get; set; }
        public string Kind { get; set; } // class, struct, interface, enum, delegate
        public string AccessModifiers { get; set; }
        public string BaseType { get; set; }
        public List<string> Interfaces { get; set; } = new List<string>();
        public List<string> EnumMembers { get; set; } = new List<string>();
        public List<string> Fields { get; set; } = new List<string>();
        public List<string> Properties { get; set; } = new List<string>();
        public List<string> Events { get; set; } = new List<string>();
        public List<string> Constructors { get; set; } = new List<string>();
        public List<string> Methods { get; set; } = new List<string>();
    }

    public class SignatureDumperOptions
    {
        public string TargetAssemblyPath { get; set; }
        public string SearchDirectory { get; set; }
        public string OutputDirectory { get; set; } = AppDomain.CurrentDomain.BaseDirectory;
    }

    public class AssemblySignatureDumper
    {
        private static readonly HashSet<char> InvalidFileNameCharSet = BuildInvalidFileNameCharSet();
        private readonly SignatureDumperOptions _options;

        private static HashSet<char> BuildInvalidFileNameCharSet()
        {
            var set = new HashSet<char>(Path.GetInvalidFileNameChars());
            foreach (char extra in new[] { '<', '>', ':', '*', '?', '"', '|', '/', '\\' })
            {
                set.Add(extra);
            }
            return set;
        }

        public AssemblySignatureDumper(SignatureDumperOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public void Dump()
        {
            string assemblyPath = _options.TargetAssemblyPath;
            if (string.IsNullOrEmpty(assemblyPath) || !File.Exists(assemblyPath))
            {
                throw new FileNotFoundException($"Assembly not found: {assemblyPath}");
            }

            Console.WriteLine($"[SignatureDumper] Target Assembly: {assemblyPath}");
            string rawSearchDir = _options.SearchDirectory ?? Path.GetDirectoryName(assemblyPath);
            string searchDir = string.IsNullOrEmpty(rawSearchDir)
                ? rawSearchDir
                : Path.GetFullPath(rawSearchDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string melonLoaderRoot = string.IsNullOrEmpty(searchDir) ? null : Directory.GetParent(searchDir)?.FullName;

            ResolveEventHandler resolveHandler = (sender, args) =>
            {
                try
                {
                    var asmName = new AssemblyName(args.Name).Name + ".dll";
                    var candidatePaths = new List<string> { Path.Combine(searchDir, asmName) };

                    if (melonLoaderRoot != null)
                    {
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, "net6", asmName));
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, "net472", asmName));
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, "net35", asmName));
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, "Dependencies", "SupportModules", asmName));
                        candidatePaths.Add(Path.Combine(melonLoaderRoot, asmName));
                    }

                    foreach (var path in candidatePaths)
                    {
                        if (File.Exists(path))
                        {
                            return Assembly.LoadFrom(path);
                        }
                    }
                }
                catch { }
                return null;
            };

            AppDomain.CurrentDomain.AssemblyResolve += resolveHandler;
            try
            {
                Assembly asm = Assembly.LoadFrom(assemblyPath);
                Type[] types;

                try
                {
                    types = asm.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray();
                    Console.WriteLine($"[SignatureDumper] Warning: Loaded {types.Length} types with some unresolved dependencies.");
                    foreach (var loaderEx in ex.LoaderExceptions.Where(e => e != null).Select(e => e.Message).Distinct().Take(5))
                    {
                        Console.WriteLine($"[SignatureDumper]   LoaderException: {loaderEx}");
                    }
                }

                Console.WriteLine($"[SignatureDumper] Analyzing {types.Length} types...");

                List<TypeSignatureInfo> infos = new List<TypeSignatureInfo>(types.Length);

                foreach (var type in types.OrderBy(t => t.Namespace).ThenBy(t => t.Name))
                {
                    try
                    {
                        infos.Add(AnalyzeType(type));
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[SignatureDumper] Error analyzing type '{type.FullName}': {ex.Message}");
                    }
                }

                Directory.CreateDirectory(_options.OutputDirectory);
                WriteIndividualFiles(_options.OutputDirectory, infos);
                Console.WriteLine($"[SignatureDumper] Generated {infos.Count} individual C# files in folder: {_options.OutputDirectory}");
            }
            finally
            {
                AppDomain.CurrentDomain.AssemblyResolve -= resolveHandler;
            }
        }

        private TypeSignatureInfo AnalyzeType(Type type)
        {
            var info = new TypeSignatureInfo
            {
                Namespace = type.Namespace ?? "<global>",
                Name = GetTypeName(type),
                RawTypeName = GetFileBaseName(type),
                FullName = type.FullName ?? type.Name
            };

            if (type.IsPublic || type.IsNestedPublic) info.AccessModifiers = "public";
            else if (type.IsNestedPrivate) info.AccessModifiers = "private";
            else if (type.IsNestedFamily) info.AccessModifiers = "protected";
            else if (type.IsNestedAssembly || type.IsNotPublic) info.AccessModifiers = "internal";
            else if (type.IsNestedFamORAssem) info.AccessModifiers = "protected internal";
            else if (type.IsNestedFamANDAssem) info.AccessModifiers = "private protected";
            else info.AccessModifiers = "internal";

            if (type.IsEnum)
            {
                info.Kind = "enum";
                foreach (var name in Enum.GetNames(type))
                {
                    try
                    {
                        var val = Convert.ChangeType(Enum.Parse(type, name), Enum.GetUnderlyingType(type));
                        info.EnumMembers.Add($"{name} = {val}");
                    }
                    catch
                    {
                        info.EnumMembers.Add(name);
                    }
                }
                return info;
            }

            if (type.IsInterface) info.Kind = "interface";
            else if (typeof(Delegate).IsAssignableFrom(type)) info.Kind = "delegate";
            else if (type.IsValueType) info.Kind = "struct";
            else info.Kind = "class";

            if (type.IsAbstract && type.IsSealed) info.AccessModifiers += " static";
            else if (type.IsAbstract && !type.IsInterface) info.AccessModifiers += " abstract";
            else if (type.IsSealed && !type.IsValueType) info.AccessModifiers += " sealed";

            if (type.BaseType != null && type.BaseType != typeof(object) && type.BaseType != typeof(ValueType))
            {
                info.BaseType = GetTypeName(type.BaseType);
            }

            foreach (var iface in type.GetInterfaces())
            {
                info.Interfaces.Add(GetTypeName(iface));
            }

            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            foreach (var field in type.GetFields(flags))
            {
                if (field.IsSpecialName) continue;
                try
                {
                    string mods = GetFieldModifiers(field);
                    string fType = GetTypeName(field.FieldType);
                    string val = "";
                    if (field.IsLiteral && !field.IsInitOnly)
                    {
                        try { val = $" = {FormatLiteralValue(field.GetRawConstantValue())}"; } catch { }
                    }
                    info.Fields.Add($"{mods} {fType} {field.Name}{val};");
                }
                catch (Exception ex)
                {
                    info.Fields.Add($"// [SignatureDumper] 필드 생략 ({field.Name}): {ex.GetType().Name}");
                }
            }

            foreach (var prop in type.GetProperties(flags))
            {
                try
                {
                    string pType = GetTypeName(prop.PropertyType);
                    var getMethod = prop.GetGetMethod(true);
                    var setMethod = prop.GetSetMethod(true);

                    string getAccess = getMethod != null ? GetMethodAccess(getMethod) : null;
                    string setAccess = setMethod != null ? GetMethodAccess(setMethod) : null;
                    string access = PickBroaderAccess(getAccess, setAccess);
                    bool isStatic = (getMethod != null && getMethod.IsStatic) || (setMethod != null && setMethod.IsStatic);
                    string staticMod = isStatic ? " static" : "";

                    string getStr = getMethod != null ? (getAccess == access ? "get; " : $"{getAccess} get; ") : "";
                    string setStr = setMethod != null ? (setAccess == access ? "set; " : $"{setAccess} set; ") : "";

                    var indexParams = prop.GetIndexParameters();
                    string propDecl = indexParams.Length > 0
                        ? $"this[{string.Join(", ", indexParams.Select(FormatParameter))}]"
                        : prop.Name;

                    info.Properties.Add($"{access}{staticMod} {pType} {propDecl} {{ {getStr}{setStr}}}");
                }
                catch (Exception ex)
                {
                    info.Properties.Add($"// [SignatureDumper] 프로퍼티 생략 ({prop.Name}): {ex.GetType().Name}");
                }
            }

            foreach (var ev in type.GetEvents(flags))
            {
                try
                {
                    string eType = GetTypeName(ev.EventHandlerType);
                    var addMethod = ev.GetAddMethod(true) ?? ev.GetRemoveMethod(true);
                    string evAccess = addMethod != null ? GetMethodAccess(addMethod) : "public";
                    string evStatic = addMethod != null && addMethod.IsStatic ? " static" : "";
                    info.Events.Add($"{evAccess}{evStatic} event {eType} {ev.Name};");
                }
                catch (Exception ex)
                {
                    info.Events.Add($"// [SignatureDumper] 이벤트 생략 ({ev.Name}): {ex.GetType().Name}");
                }
            }

            foreach (var ctor in type.GetConstructors(flags))
            {
                try
                {
                    string paramsStr = string.Join(", ", ctor.GetParameters().Select(FormatParameter));
                    if (ctor.IsStatic)
                    {
                        info.Constructors.Add($"static {info.Name}({paramsStr});");
                    }
                    else
                    {
                        string access = GetMethodAccess(ctor);
                        info.Constructors.Add($"{access} {info.Name}({paramsStr});");
                    }
                }
                catch (Exception ex)
                {
                    info.Constructors.Add($"// [SignatureDumper] 생성자 생략: {ex.GetType().Name}");
                }
            }

            foreach (var method in type.GetMethods(flags))
            {
                if (method.IsSpecialName) continue;
                try
                {
                    string access = GetMethodAccess(method);
                    string mods = GetMethodModifiers(method);
                    string retType = GetTypeName(method.ReturnType);
                    string paramsStr = string.Join(", ", method.GetParameters().Select(FormatParameter));
                    string genArgs = method.IsGenericMethod ? $"<{string.Join(", ", method.GetGenericArguments().Select(t => t.Name))}>" : "";

                    info.Methods.Add($"{access}{mods} {retType} {method.Name}{genArgs}({paramsStr});");
                }
                catch (Exception ex)
                {
                    info.Methods.Add($"// [SignatureDumper] 메서드 생략 ({method.Name}): {ex.GetType().Name}");
                }
            }

            return info;
        }

        private string FormatParameter(ParameterInfo p)
        {
            string prefix = "";
            if (p.IsOut) prefix = "out ";
            else if (p.ParameterType.IsByRef) prefix = "ref ";
            else
            {
                try
                {
                    if (p.GetCustomAttributes(typeof(ParamArrayAttribute), false).Any()) prefix = "params ";
                }
                catch { }
            }

            string typeName = GetTypeName(p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType);
            string def = "";

            try
            {
                if (p.HasDefaultValue)
                {
                    object rawDefault = p.DefaultValue;
                    if (!(rawDefault is DBNull) && !(rawDefault is Missing))
                    {
                        def = $" = {FormatLiteralValue(rawDefault)}";
                    }
                }
            }
            catch { }

            return $"{prefix}{typeName} {p.Name}{def}";
        }

        private static string FormatLiteralValue(object value)
        {
            if (value == null) return "null";
            if (value is string s) return $"\"{EscapeStringLiteral(s)}\"";
            if (value is char c) return $"'{EscapeCharLiteral(c)}'";
            if (value is bool b) return b ? "true" : "false";
            if (value is float f) return f.ToString(CultureInfo.InvariantCulture) + "f";
            if (value is IFormattable formattable) return formattable.ToString(null, CultureInfo.InvariantCulture);
            return value.ToString();
        }

        private static string EscapeCharLiteral(char c)
        {
            switch (c)
            {
                case '\\': return "\\\\";
                case '\'': return "\\'";
                case '\0': return "\\0";
                case '\n': return "\\n";
                case '\r': return "\\r";
                case '\t': return "\\t";
                default: return char.IsControl(c) ? $"\\u{(int)c:X4}" : c.ToString();
            }
        }

        private static string EscapeStringLiteral(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\0': sb.Append("\\0"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        private string GetFieldModifiers(FieldInfo f)
        {
            string access = f.IsPublic ? "public"
                : (f.IsPrivate ? "private"
                : (f.IsFamily ? "protected"
                : (f.IsFamilyOrAssembly ? "protected internal"
                : (f.IsFamilyAndAssembly ? "private protected"
                : "internal"))));
            if (f.IsLiteral) return $"{access} const";
            if (f.IsStatic && f.IsInitOnly) return $"{access} static readonly";
            if (f.IsStatic) return $"{access} static";
            if (f.IsInitOnly) return $"{access} readonly";
            return access;
        }

        private static string GetFileBaseName(Type type)
        {
            if (type.DeclaringType == null) return type.Name;

            var parts = new Stack<string>();
            for (Type cur = type; cur != null; cur = cur.DeclaringType)
            {
                parts.Push(cur.Name);
            }
            return string.Join(".", parts);
        }

        private static string PickBroaderAccess(string first, string second)
        {
            if (string.IsNullOrEmpty(first)) return string.IsNullOrEmpty(second) ? "public" : second;
            if (string.IsNullOrEmpty(second)) return first;
            return AccessRank(first) >= AccessRank(second) ? first : second;
        }

        private static int AccessRank(string access)
        {
            switch (access)
            {
                case "public": return 5;
                case "protected internal": return 4;
                case "internal": return 3;
                case "protected": return 2;
                case "private protected": return 1;
                default: return 0;
            }
        }

        private string GetMethodAccess(MethodBase m)
        {
            if (m.IsPublic) return "public";
            if (m.IsPrivate) return "private";
            if (m.IsFamily) return "protected";
            if (m.IsAssembly) return "internal";
            if (m.IsFamilyOrAssembly) return "protected internal";
            if (m.IsFamilyAndAssembly) return "private protected";
            return "internal";
        }

        private string GetMethodModifiers(MethodBase m)
        {
            var parts = new List<string>();
            if (m.IsStatic) parts.Add("static");
            if (m.IsAbstract) parts.Add("abstract");
            else if (m.IsVirtual && !m.IsFinal) parts.Add("virtual");
            return parts.Count > 0 ? " " + string.Join(" ", parts) : "";
        }

        private string GetTypeName(Type t)
        {
            if (t == null) return "void";
            if (t == typeof(void)) return "void";
            if (t.IsByRef) return GetTypeName(t.GetElementType());
            if (t.IsPointer) return GetTypeName(t.GetElementType()) + "*";
            if (t.IsArray)
            {
                string rank = new string(',', t.GetArrayRank() - 1);
                return $"{GetTypeName(t.GetElementType())}[{rank}]";
            }
            if (Nullable.GetUnderlyingType(t) is Type underlying)
            {
                return $"{GetTypeName(underlying)}?";
            }
            if (t == typeof(int)) return "int";
            if (t == typeof(long)) return "long";
            if (t == typeof(short)) return "short";
            if (t == typeof(byte)) return "byte";
            if (t == typeof(bool)) return "bool";
            if (t == typeof(float)) return "float";
            if (t == typeof(double)) return "double";
            if (t == typeof(string)) return "string";
            if (t == typeof(object)) return "object";

            if (t.IsGenericType)
            {
                string genericName = t.Name.Split('`')[0];
                var typeArgs = string.Join(", ", t.GetGenericArguments().Select(GetTypeName));
                return $"{genericName}<{typeArgs}>";
            }

            return t.Name;
        }

        private void WriteIndividualFiles(string decompileDir, List<TypeSignatureInfo> infos)
        {
            foreach (var info in infos)
            {
                string nsPath = info.Namespace == "<global>" || string.IsNullOrEmpty(info.Namespace) ? "Global" : info.Namespace.Replace('.', Path.DirectorySeparatorChar);
                string targetDir = Path.Combine(decompileDir, nsPath);
                Directory.CreateDirectory(targetDir);

                string safeFileName = SanitizeFileName(info.RawTypeName ?? info.Name) + ".cs";
                string filePath = Path.Combine(targetDir, safeFileName);

                using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
                {
                    writer.WriteLine("using System;");
                    writer.WriteLine("using System.Collections.Generic;");
                    writer.WriteLine("using UnityEngine;");
                    writer.WriteLine();

                    string nsHeader = info.Namespace == "<global>" || string.IsNullOrEmpty(info.Namespace) ? "Global" : info.Namespace;
                    writer.WriteLine($"namespace {nsHeader}");
                    writer.WriteLine("{");

                    string baseClause = "";
                    var bases = new List<string>();
                    if (!string.IsNullOrEmpty(info.BaseType)) bases.Add(info.BaseType);
                    if (info.Interfaces != null && info.Interfaces.Count > 0) bases.AddRange(info.Interfaces);
                    if (bases.Count > 0) baseClause = $" : {string.Join(", ", bases)}";

                    writer.WriteLine($"    {info.AccessModifiers} {info.Kind} {info.Name}{baseClause}");
                    writer.WriteLine("    {");

                    if (info.Kind == "enum")
                    {
                        foreach (var member in info.EnumMembers)
                        {
                            writer.WriteLine($"        {member},");
                        }
                    }
                    else
                    {
                        if (info.Fields.Count > 0)
                        {
                            writer.WriteLine("        // Fields");
                            foreach (var field in info.Fields) writer.WriteLine($"        {field}");
                            writer.WriteLine();
                        }

                        if (info.Properties.Count > 0)
                        {
                            writer.WriteLine("        // Properties");
                            foreach (var prop in info.Properties) writer.WriteLine($"        {prop}");
                            writer.WriteLine();
                        }

                        if (info.Events.Count > 0)
                        {
                            writer.WriteLine("        // Events");
                            foreach (var ev in info.Events) writer.WriteLine($"        {ev}");
                            writer.WriteLine();
                        }

                        if (info.Constructors.Count > 0)
                        {
                            writer.WriteLine("        // Constructors");
                            foreach (var ctor in info.Constructors) writer.WriteLine($"        {ctor}");
                            writer.WriteLine();
                        }

                        if (info.Methods.Count > 0)
                        {
                            writer.WriteLine("        // Methods");
                            foreach (var method in info.Methods) writer.WriteLine($"        {method}");
                        }
                    }

                    writer.WriteLine("    }");
                    writer.WriteLine("}");
                }
            }
        }

        private string SanitizeFileName(string fileName)
        {
            var sb = new StringBuilder(fileName.Length);
            foreach (char c in fileName)
            {
                sb.Append(InvalidFileNameCharSet.Contains(c) ? '_' : c);
            }
            return sb.ToString();
        }
    }
}
