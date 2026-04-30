// Copyright (c) 2026 Estevan Hernandez. Licensed under the MIT License.
// Reflection-based contract enforcement of metadata-schema.md v1 fields.
// Every field listed in the table is asserted as init-only on the right record.
// PRD invariant 6 (schema is contract) is encoded here in code.
using System;
using System.Linq;
using System.Reflection;
using SnipSnap.Schema;
using Xunit;

namespace SnipSnap.UnitTests;

public class Schema_FrozenFields_Tests
{
    [Theory]
    [InlineData(typeof(SnipSnapMetadata), "SchemaVersion", typeof(string))]
    [InlineData(typeof(SnipSnapMetadata), "CapturedAt", typeof(DateTimeOffset))]
    [InlineData(typeof(SnipSnapMetadata), "CaptureTool", typeof(string))]
    [InlineData(typeof(SnipSnapMetadata), "SnipType", typeof(SnipType))]
    [InlineData(typeof(SnipSnapMetadata), "App", typeof(AppRecord))]
    [InlineData(typeof(SnipSnapMetadata), "Window", typeof(WindowRecord))]
    [InlineData(typeof(SnipSnapMetadata), "Source", typeof(SourceRecord))]
    [InlineData(typeof(SnipSnapMetadata), "Monitor", typeof(MonitorRecord))]
    [InlineData(typeof(AppRecord), "ProcessName", typeof(string))]
    [InlineData(typeof(AppRecord), "ProcessPath", typeof(string))]
    [InlineData(typeof(AppRecord), "WindowClass", typeof(string))]
    [InlineData(typeof(WindowRecord), "Title", typeof(string))]
    [InlineData(typeof(WindowRecord), "TitleRedacted", typeof(bool))]
    [InlineData(typeof(WindowRecord), "RedactionRulesFired", typeof(System.Collections.Generic.IReadOnlyList<string>))]
    [InlineData(typeof(SourceRecord), "UrlOrigin", typeof(string))]
    [InlineData(typeof(MonitorRecord), "Index", typeof(int))]
    [InlineData(typeof(MonitorRecord), "DpiScale", typeof(double))]
    [InlineData(typeof(MonitorRecord), "Geometry", typeof(string))]
    public void V1Field_IsPresent_AsInitOnly_OnExpectedType(Type recordType, string propertyName, Type expectedType)
    {
        var prop = recordType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(prop);

        // Property type must match (allowing nullable annotations to differ — e.g. string vs string?).
        var actual = Nullable.GetUnderlyingType(prop!.PropertyType) ?? prop.PropertyType;
        var expected = Nullable.GetUnderlyingType(expectedType) ?? expectedType;
        Assert.Equal(expected, actual);

        // Init-only: setter exists but is the IsExternalInit modreq.
        var setter = prop.GetSetMethod(nonPublic: true);
        Assert.NotNull(setter);
        var modifiers = setter!.ReturnParameter.GetRequiredCustomModifiers();
        Assert.Contains(modifiers, m => m.FullName == "System.Runtime.CompilerServices.IsExternalInit");
    }

    [Fact]
    public void Records_Are_Sealed()
    {
        Assert.True(typeof(SnipSnapMetadata).IsSealed);
        Assert.True(typeof(AppRecord).IsSealed);
        Assert.True(typeof(WindowRecord).IsSealed);
        Assert.True(typeof(SourceRecord).IsSealed);
        Assert.True(typeof(MonitorRecord).IsSealed);
    }

    [Fact]
    public void SchemaNamespace_Constant_MatchesFrozenUri()
    {
        // Either the canonical snipsnap.dev URI or the documented fallback.
        // KTD-6 / OS-2: the constant is the source of truth; this test pins it.
        Assert.True(
            SnipSnapMetadata.SchemaNamespace == "https://snipsnap.dev/xmp/1.0/" ||
            SnipSnapMetadata.SchemaNamespace == "https://github.com/estevanhernandez-stack-ed/SnipSnap/xmp/1.0/",
            $"SchemaNamespace was '{SnipSnapMetadata.SchemaNamespace}', expected canonical or fallback URI per KTD-6.");
    }

    [Fact]
    public void SnipType_Enum_HasAllV1Values()
    {
        var values = Enum.GetNames(typeof(SnipType)).ToHashSet();
        Assert.Contains("Region", values);
        Assert.Contains("Window", values);
        Assert.Contains("Fullscreen", values);
        Assert.Contains("Unknown", values);
    }
}
