using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace RetargetScanner
{
    /// <summary>모드가 컴파일 때 참조한 게임 타입·멤버 한 건. TSV 한 줄과 같습니다.</summary>
    internal sealed class ApiRefRow
    {
        public string Assembly;
        public string Type;
        public string Member;    // 타입만 쓰인 경우 빈칸
        public string Kind;      // type / method / field
        public string Signature; // 선택: .ctor 등의 매개변수 시그니처 "(T1, T2)"

        public const string Header = "Assembly\tType\tMember\tKind\tSignature";

        public string ToTsv() => string.Join("\t", Assembly, Type, Member, Kind, Signature ?? "");

        public static ApiRefRow FromTsv(string line)
        {
            string[] c = line.Split('\t');
            return new ApiRefRow
            {
                Assembly = c[0],
                Type = c[1],
                Member = c[2],
                Kind = c[3],
                Signature = c.Length > 4 ? c[4] : ""
            };
        }
    }

    /// <summary>
    /// 모드 DLL의 메타데이터(TypeRef / TypeSpec / MemberRef 표)에서 게임 어셈블리를 가리키는 참조를 전부 뽑습니다.
    /// 2편에서 "빌드하면 나올 컴파일 오류 목록"을 빌드 전에, 후보와 함께 미리 보는 용도입니다.
    /// 프로퍼티는 접근자 메서드(get_X / set_X)로 나옵니다. Il2CppInterop은 게임 필드도 프로퍼티로 감쌉니다.
    /// 잡지 못하는 것: 리플렉션·래퍼에 문자열로 쓴 멤버 이름(1편 ModReflection).
    /// </summary>
    internal static class ApiRefExtractor
    {
        public static List<ApiRefRow> Extract(string modDllPath)
        {
            using var stream = File.OpenRead(modDllPath);
            using var pe = new PEReader(stream);
            MetadataReader md = pe.GetMetadataReader();

            var rows = new Dictionary<string, ApiRefRow>(StringComparer.Ordinal);
            var sigProvider = new TypeRefProvider();

            foreach (TypeReferenceHandle h in md.TypeReferences)
            {
                if (TryDescribe(md, h, out string asm, out string type) && GameAssemblies.IsGameAssembly(asm))
                {
                    AddRow(rows, new ApiRefRow { Assembly = asm, Type = type, Member = "", Kind = "type", Signature = "" });
                }
            }

            int typeSpecCount = md.GetTableRowCount(TableIndex.TypeSpec);
            for (int row = 1; row <= typeSpecCount; row++)
            {
                TypeSpecification ts = md.GetTypeSpecification(MetadataTokens.TypeSpecificationHandle(row));
                TypeNode node = ts.DecodeSignature(sigProvider, null);
                CollectGameTypes(node, rows);
            }

            foreach (MemberReferenceHandle h in md.MemberReferences)
            {
                MemberReference mr = md.GetMemberReference(h);
                string asm = null;
                string type = null;

                if (mr.Parent.Kind == HandleKind.TypeReference)
                {
                    if (!TryDescribe(md, (TypeReferenceHandle)mr.Parent, out asm, out type)) continue;
                }
                else if (mr.Parent.Kind == HandleKind.TypeSpecification)
                {
                    TypeSpecification ts = md.GetTypeSpecification((TypeSpecificationHandle)mr.Parent);
                    TypeNode node = ts.DecodeSignature(sigProvider, null);
                    asm = node?.Assembly;
                    type = node?.FullName;
                }
                else
                {
                    continue;
                }

                if (string.IsNullOrEmpty(asm) || string.IsNullOrEmpty(type) || !GameAssemblies.IsGameAssembly(asm)) continue;

                string memberName = md.GetString(mr.Name);
                string kind = mr.GetKind() == MemberReferenceKind.Field ? "field" : "method";
                string sig = "";
                if (memberName == ".ctor" && kind == "method")
                {
                    try
                    {
                        MethodSignature<TypeNode> ms = mr.DecodeMethodSignature(sigProvider, null);
                        sig = "(" + string.Join(", ", ms.ParameterTypes.Select(p => p?.DisplayName ?? "?")) + ")";
                    }
                    catch { }
                }

                AddRow(rows, new ApiRefRow { Assembly = asm, Type = type, Member = memberName, Kind = kind, Signature = sig });
            }

            return rows.Values.OrderBy(r => r.Assembly).ThenBy(r => r.Type).ThenBy(r => r.Member).ThenBy(r => r.Signature).ToList();
        }

        private static void CollectGameTypes(TypeNode node, Dictionary<string, ApiRefRow> rows)
        {
            if (node == null) return;
            if (!string.IsNullOrEmpty(node.Assembly) && !string.IsNullOrEmpty(node.FullName) && GameAssemblies.IsGameAssembly(node.Assembly))
            {
                AddRow(rows, new ApiRefRow { Assembly = node.Assembly, Type = node.FullName, Member = "", Kind = "type", Signature = "" });
            }
            if (node.Inner != null) CollectGameTypes(node.Inner, rows);
            if (node.TypeArgs != null)
            {
                foreach (TypeNode arg in node.TypeArgs) CollectGameTypes(arg, rows);
            }
        }

        private static void AddRow(Dictionary<string, ApiRefRow> rows, ApiRefRow row) => rows.TryAdd(row.ToTsv(), row);

        /// <summary>TypeRef의 전체 이름(중첩은 Outer+Inner)과 그 타입이 사는 어셈블리 이름을 구합니다.</summary>
        private static bool TryDescribe(MetadataReader md, TypeReferenceHandle h, out string assembly, out string fullName)
        {
            assembly = null;
            fullName = null;
            var names = new Stack<string>();
            TypeReference tr = md.GetTypeReference(h);

            for (int depth = 0; depth < 16; depth++)
            {
                string ns = md.GetString(tr.Namespace);
                string name = md.GetString(tr.Name);
                names.Push(string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}");

                EntityHandle scope = tr.ResolutionScope;
                if (scope.Kind == HandleKind.TypeReference)
                {
                    tr = md.GetTypeReference((TypeReferenceHandle)scope);
                    continue;
                }
                if (scope.Kind != HandleKind.AssemblyReference) return false;

                assembly = md.GetString(md.GetAssemblyReference((AssemblyReferenceHandle)scope).Name);
                fullName = string.Join("+", names);
                return true;
            }
            return false;
        }

        private sealed class TypeNode
        {
            public string Assembly;
            public string FullName;
            public string DisplayName;
            public TypeNode Inner;
            public TypeNode[] TypeArgs;
        }

        private sealed class TypeRefProvider : ISignatureTypeProvider<TypeNode, object>
        {
            public TypeNode GetPrimitiveType(PrimitiveTypeCode typeCode)
            {
                string name = typeCode switch
                {
                    PrimitiveTypeCode.Void => "System.Void",
                    PrimitiveTypeCode.Boolean => "System.Boolean",
                    PrimitiveTypeCode.Char => "System.Char",
                    PrimitiveTypeCode.SByte => "System.SByte",
                    PrimitiveTypeCode.Byte => "System.Byte",
                    PrimitiveTypeCode.Int16 => "System.Int16",
                    PrimitiveTypeCode.UInt16 => "System.UInt16",
                    PrimitiveTypeCode.Int32 => "System.Int32",
                    PrimitiveTypeCode.UInt32 => "System.UInt32",
                    PrimitiveTypeCode.Int64 => "System.Int64",
                    PrimitiveTypeCode.UInt64 => "System.UInt64",
                    PrimitiveTypeCode.Single => "System.Single",
                    PrimitiveTypeCode.Double => "System.Double",
                    PrimitiveTypeCode.String => "System.String",
                    PrimitiveTypeCode.IntPtr => "System.IntPtr",
                    PrimitiveTypeCode.UIntPtr => "System.UIntPtr",
                    PrimitiveTypeCode.Object => "System.Object",
                    _ => typeCode.ToString()
                };
                return new TypeNode { DisplayName = name };
            }

            public TypeNode GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
            {
                TypeDefinition td = reader.GetTypeDefinition(handle);
                string ns = reader.GetString(td.Namespace);
                string name = reader.GetString(td.Name);
                string full = string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
                return new TypeNode { FullName = full, DisplayName = full };
            }

            public TypeNode GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
            {
                return TryDescribe(reader, handle, out string asm, out string full)
                    ? new TypeNode { Assembly = asm, FullName = full, DisplayName = full }
                    : new TypeNode { DisplayName = "?" };
            }

            public TypeNode GetSZArrayType(TypeNode elementType) =>
                new TypeNode { DisplayName = $"{elementType?.DisplayName ?? "?"}[]", Inner = elementType };

            public TypeNode GetArrayType(TypeNode elementType, ArrayShape shape) =>
                new TypeNode { DisplayName = $"{elementType?.DisplayName ?? "?"}[{new string(',', Math.Max(0, shape.Rank - 1))}]", Inner = elementType };

            public TypeNode GetByReferenceType(TypeNode elementType) =>
                new TypeNode { DisplayName = $"{elementType?.DisplayName ?? "?"}&", Inner = elementType };

            public TypeNode GetPointerType(TypeNode elementType) =>
                new TypeNode { DisplayName = $"{elementType?.DisplayName ?? "?"}*", Inner = elementType };

            public TypeNode GetGenericInstantiation(TypeNode genericType, ImmutableArray<TypeNode> typeArguments) =>
                new TypeNode
                {
                    Assembly = genericType?.Assembly,
                    FullName = genericType?.FullName,
                    DisplayName = $"{genericType?.FullName ?? "?"}[{string.Join(",", typeArguments.Select(a => a?.DisplayName ?? "?"))}]",
                    Inner = genericType,
                    TypeArgs = typeArguments.ToArray()
                };

            public TypeNode GetGenericMethodParameter(object genericContext, int index) => new TypeNode { DisplayName = $"!!{index}" };
            public TypeNode GetGenericTypeParameter(object genericContext, int index) => new TypeNode { DisplayName = $"!{index}" };
            public TypeNode GetFunctionPointerType(MethodSignature<TypeNode> signature) => new TypeNode { DisplayName = "fnptr" };
            public TypeNode GetModifiedType(TypeNode modifier, TypeNode unmodifiedType, bool isRequired) => unmodifiedType;
            public TypeNode GetPinnedType(TypeNode elementType) => elementType;

            public TypeNode GetTypeFromSpecification(MetadataReader reader, object genericContext, TypeSpecificationHandle handle, byte rawTypeKind) =>
                reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
        }
    }
}
