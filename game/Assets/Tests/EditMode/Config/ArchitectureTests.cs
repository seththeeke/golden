using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Golden.Config.Tests
{
    /// <summary>Rule 3.3.5 of docs/specs/00-foundation.md: the assembly table is enforced from the .asmdef files.</summary>
    [NoAutoStaticsCleanup]
    public sealed class ArchitectureTests
    {
        [Serializable]
        private sealed class AsmDef
        {
            public string name = "";
            public string[] references = Array.Empty<string>();
            public string[] includePlatforms = Array.Empty<string>();
            public bool overrideReferences;
            public string[] precompiledReferences = Array.Empty<string>();
            public string[] defineConstraints = Array.Empty<string>();
            public bool noEngineReferences;
        }

        private sealed class Expected
        {
            public Expected(string[] references, string[] precompiled, string[] platforms, string[] defines, bool overrideReferences, bool noEngineReferences)
            {
                References = references;
                Precompiled = precompiled;
                Platforms = platforms;
                Defines = defines;
                OverrideReferences = overrideReferences;
                NoEngineReferences = noEngineReferences;
            }

            public string[] References { get; }
            public string[] Precompiled { get; }
            public string[] Platforms { get; }
            public string[] Defines { get; }
            public bool OverrideReferences { get; }
            public bool NoEngineReferences { get; }
        }

        private static readonly string[] _none = Array.Empty<string>();
        private static readonly string[] _editor = { "Editor" };
        private static readonly string[] _tests = { "UNITY_INCLUDE_TESTS" };

        private static readonly Dictionary<string, Expected> _table = new Dictionary<string, Expected>
        {
            ["Golden.Core"] = new Expected(_none, new[] { "Newtonsoft.Json.dll" }, _none, _none, true, true),
            ["Golden.Config"] = new Expected(new[] { "Golden.Core" }, _none, _none, _none, false, false),
            ["Golden.Runtime"] = new Expected(new[] { "Golden.Core", "Golden.Config", "Unity.InputSystem", "Unity.RenderPipelines.Universal.Runtime" }, _none, _none, _none, false, false),
            ["Golden.Presentation"] = new Expected(new[] { "Golden.Core", "Unity.RenderPipelines.Universal.Runtime" }, _none, _none, _none, false, false),
            ["Golden.DevTools"] = new Expected(new[] { "Golden.Core", "Golden.Config", "Golden.Runtime", "Unity.InputSystem" }, _none, _none, new[] { "UNITY_EDITOR || DEVELOPMENT_BUILD" }, false, false),
            ["Golden.Editor"] = new Expected(new[] { "Golden.Core", "Golden.Config", "Golden.Runtime", "Golden.Presentation", "Golden.DevTools", "Unity.RenderPipelines.Core.Runtime", "Unity.RenderPipelines.Universal.Runtime" }, _none, _editor, _none, false, false),
            ["Golden.Core.Tests"] = new Expected(new[] { "Golden.Core", "UnityEngine.TestRunner", "UnityEditor.TestRunner" }, new[] { "nunit.framework.dll", "Newtonsoft.Json.dll" }, _editor, _tests, true, false),
            ["Golden.Config.Tests"] = new Expected(new[] { "Golden.Core", "Golden.Config", "UnityEngine.TestRunner", "UnityEditor.TestRunner" }, new[] { "nunit.framework.dll" }, _editor, _tests, true, false),
            ["Golden.Runtime.Tests"] = new Expected(new[] { "Golden.Core", "Golden.Config", "Golden.Runtime", "Golden.Presentation", "Golden.DevTools", "Unity.InputSystem", "Unity.InputSystem.TestFramework", "UnityEngine.TestRunner" }, new[] { "nunit.framework.dll" }, _none, _tests, true, false),
        };

        private static IEnumerable<string> AsmDefPaths()
        {
            foreach (var root in new[] { "Scripts", "Tests" })
            {
                foreach (var path in Directory.GetFiles(Path.Combine(Application.dataPath, root), "*.asmdef", SearchOption.AllDirectories))
                {
                    yield return path;
                }
            }
        }

        private static Dictionary<string, (AsmDef Def, string Path)> Load() =>
            AsmDefPaths().Select(path => (Def: JsonUtility.FromJson<AsmDef>(File.ReadAllText(path)), Path: path))
                .ToDictionary(entry => entry.Def.name, entry => entry);

        [Test]
        public void AssemblySetMatchesTable()
        {
            CollectionAssert.AreEquivalent(_table.Keys, Load().Keys);
        }

        [Test]
        public void EachAssemblyMatchesItsRow()
        {
            foreach (var (name, (def, _)) in Load())
            {
                var row = _table[name];
                CollectionAssert.AreEquivalent(row.References, def.references, $"{name} references");
                CollectionAssert.AreEquivalent(row.Precompiled, def.precompiledReferences, $"{name} precompiled references");
                CollectionAssert.AreEquivalent(row.Platforms, def.includePlatforms, $"{name} platforms");
                CollectionAssert.AreEquivalent(row.Defines, def.defineConstraints, $"{name} define constraints");
                Assert.AreEqual(row.OverrideReferences, def.overrideReferences, $"{name} overrideReferences");
                Assert.AreEqual(row.NoEngineReferences, def.noEngineReferences, $"{name} noEngineReferences");
            }
        }

        [Test]
        public void EachAssemblyHasCompilerOptions()
        {
            foreach (var (name, (_, path)) in Load())
            {
                var rsp = Path.Combine(Path.GetDirectoryName(path)!, "csc.rsp");
                Assert.IsTrue(File.Exists(rsp), $"{name} has no csc.rsp");
                var lines = File.ReadAllLines(rsp);
                CollectionAssert.Contains(lines, "-warnaserror+", $"{name} csc.rsp");
                CollectionAssert.Contains(lines, "-nullable:enable", $"{name} csc.rsp");
            }
        }

        [Test]
        public void NoCompilerOptionsAtAssetsRoot()
        {
            Assert.IsFalse(File.Exists(Path.Combine(Application.dataPath, "csc.rsp")));
        }
    }
}
