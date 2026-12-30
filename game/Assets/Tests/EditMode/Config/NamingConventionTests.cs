using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Golden.Config.Tests
{
    /// <summary>Rule 3.3.6 of docs/specs/00-foundation.md.</summary>
    public sealed class NamingConventionTests
    {
        private static readonly string[] _assemblies = { "Golden.Core", "Golden.Config", "Golden.Runtime", "Golden.Presentation", "Golden.DevTools" };
        private static readonly Regex _pascal = new Regex("^[A-Z][A-Za-z0-9]*$");
        private static readonly Regex _privateField = new Regex("^_[a-z][A-Za-z0-9]*$");
        private static readonly Regex _serializedField = new Regex("^[a-z][A-Za-z0-9]*$");
        private static readonly Regex _enumMember = new Regex("^[A-Z][A-Z0-9_]*$");

        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static IEnumerable<(string Assembly, Type Type)> Types()
        {
            var loaded = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies();
            foreach (var name in _assemblies)
            {
                var assembly = loaded.FirstOrDefault(a => a.GetName().Name == name);
                if (assembly == null)
                {
                    continue;
                }

                foreach (var type in assembly.GetTypes().Where(t => !IsGenerated(t) && !IsCompilerSupport(t)))
                {
                    yield return (name, type);
                }
            }
        }

        /// <summary>The C# 9 records shim <c>System.Runtime.CompilerServices.IsExternalInit</c> lives in the compiler's namespace by necessity.</summary>
        private static bool IsCompilerSupport(Type type) =>
            type.FullName == "System.Runtime.CompilerServices.IsExternalInit" || IsGeneratedInput(type);

        /// <summary>The Input System writes <c>GoldenInput</c> and its nested types from the .inputactions asset; its names are the generator's.</summary>
        private static bool IsGeneratedInput(Type type) =>
            type.FullName == "Golden.Runtime.Input.GoldenInput" || (type.DeclaringType != null && IsGeneratedInput(type.DeclaringType));

        private static bool IsGenerated(MemberInfo member) =>
            member.Name.Contains('<') || member.IsDefined(typeof(CompilerGeneratedAttribute), false)
            || (member is Type t && t.DeclaringType != null && IsGenerated(t.DeclaringType));

        private static string TypeName(Type type)
        {
            var tick = type.Name.IndexOf('`');
            return tick < 0 ? type.Name : type.Name.Substring(0, tick);
        }

        private static bool IsVisible(MethodBase method) => method.IsPublic || method.IsAssembly || method.IsFamilyOrAssembly;

        public static List<string> Violations()
        {
            var problems = new List<string>();
            foreach (var (assembly, type) in Types())
            {
                if (!_pascal.IsMatch(TypeName(type)))
                {
                    problems.Add($"type {type.FullName} is not PascalCase");
                }

                if (type.Namespace == null || !(type.Namespace == assembly || type.Namespace.StartsWith(assembly + ".", StringComparison.Ordinal)))
                {
                    problems.Add($"type {type.FullName} is not in namespace {assembly}");
                }

                if (type.IsEnum)
                {
                    problems.AddRange(Enum.GetNames(type).Where(n => !_enumMember.IsMatch(n)).Select(n => $"enum member {type.FullName}.{n} is not UPPER_SNAKE"));
                    continue;
                }

                foreach (var member in type.GetMembers(All).Where(m => !IsGenerated(m)))
                {
                    var problem = Check(type, member);
                    if (problem != null)
                    {
                        problems.Add(problem);
                    }
                }
            }

            return problems;
        }

        private static string? Check(Type type, MemberInfo member)
        {
            var where = $"{type.FullName}.{member.Name}";
            switch (member)
            {
                case FieldInfo field:
                    if (field.IsPublic || field.IsAssembly || field.IsFamilyOrAssembly)
                    {
                        return _pascal.IsMatch(field.Name) ? null : $"field {where} is not PascalCase";
                    }

                    if (field.IsPrivate && !field.IsStatic)
                    {
                        if (field.IsDefined(typeof(SerializeField), false))
                        {
                            return _serializedField.IsMatch(field.Name) ? null : $"serialized field {where} is not camelCase";
                        }

                        return _privateField.IsMatch(field.Name) ? null : $"private field {where} is not _camelCase";
                    }

                    return null;
                case MethodInfo method when !method.IsSpecialName && IsVisible(method):
                    return _pascal.IsMatch(method.Name) ? null : $"method {where} is not PascalCase";
                case PropertyInfo property when property.GetAccessors(true).Any(IsVisible):
                    return _pascal.IsMatch(property.Name) ? null : $"property {where} is not PascalCase";
                case EventInfo e when e.AddMethod != null && IsVisible(e.AddMethod):
                    return _pascal.IsMatch(e.Name) ? null : $"event {where} is not PascalCase";
                default:
                    return null;
            }
        }

        [Test]
        public void GameAssembliesFollowNamingConventions()
        {
            var problems = Violations();
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
