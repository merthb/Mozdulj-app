using System.Text;
using System.Text.Json;
using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutGuideBridgeTests
{
    [Theory]
    [InlineData("true",true)]
    [InlineData(" \"true\" ",true)]
    [InlineData("false",false)]
    [InlineData("\"false\"",false)]
    [InlineData(null,false)]
    [InlineData("\"\"true\"\"",false)]
    public void OnlyRecognizedTrueResponsesSucceed(string? response,bool expected) =>
        Assert.Equal(expected,WorkoutGuideBridge.IsSuccess(response));

    [Theory]
    [InlineData("hu","hu")]
    [InlineData("en","en")]
    [InlineData("');alert(1);//","hu")]
    public void LanguageUsesOnlySupportedIdentifiers(string input,string expected) =>
        Assert.Equal("window.setRigLanguage('"+expected+"')",WorkoutGuideBridge.Language(input));

    [Theory]
    [InlineData(true,false)]
    [InlineData(false,true)]
    public void ThemeUsesJavaScriptBooleanLiterals(bool dark,bool contrast)
    {
        var command=WorkoutGuideBridge.Theme(dark,contrast);
        Assert.Contains("'dark',"+(dark?"true":"false")+")",command);
        Assert.Contains("'high-contrast',"+(contrast?"true":"false")+")",command);
    }

    [Fact]
    public void TimingPayloadMatchesJavaScriptContract()
    {
        var timing=new WorkoutGuideTiming("right",7,25,true,false);
        using var json=Decode(WorkoutGuideBridge.SetTiming(timing),"setWorkoutGuideBase64");
        var root=json.RootElement;
        Assert.Equal("right",root.GetProperty("direction").GetString());
        Assert.Equal(7,root.GetProperty("elapsedSeconds").GetInt32());
        Assert.Equal(25,root.GetProperty("totalSeconds").GetInt32());
        Assert.True(root.GetProperty("playing").GetBoolean());
    }

    [Fact]
    public void RigPayloadPreservesUnicodeAndDoesNotMutateSource()
    {
        var rig=new Rig3DPose{Frames=[new(){Name="Kezdő helyzet"},new(){Name="Emelés"}]};
        var before=JsonSerializer.Serialize(rig,CatalogCodec.JsonOptions);
        using var json=Decode(WorkoutGuideBridge.LoadRig(rig),"loadRigBase64");
        var frames=json.RootElement.GetProperty("frames");
        Assert.Equal(3,frames.GetArrayLength());
        Assert.Equal("Kezdő helyzet",frames[0].GetProperty("name").GetString());
        Assert.Equal("Visszatérés",frames[2].GetProperty("name").GetString());
        Assert.Equal(before,JsonSerializer.Serialize(rig,CatalogCodec.JsonOptions));
    }

    private static JsonDocument Decode(string command,string method)
    {
        var prefix="window."+method+"('";
        Assert.StartsWith(prefix,command);
        Assert.EndsWith("')",command);
        return JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(command[prefix.Length..^2])));
    }
}
