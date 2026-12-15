using System.Text;
using System.Text.Json;
using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Rigging;

public sealed class RigEditorBridgeTests
{
    [Theory]
    [InlineData("{\"webgl\":true}",true)]
    [InlineData("\"{\\\"webgl\\\":true}\"",true)]
    [InlineData("{\"webgl\":false}",false)]
    [InlineData("{\"webgl\":\"true\"}",false)]
    [InlineData("{\"other\":\"webgl:true\"}",false)]
    [InlineData("null",false)]
    [InlineData("invalid",false)]
    [InlineData(null,false)]
    public void HealthRequiresActualBoolean(string? response,bool expected)=>
        Assert.Equal(expected,RigEditorBridge.HasWebGl(response));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PayloadDecodesUnicodeWithOptionalJsonWrapper(bool quoted)
    {
        var encoded=Convert.ToBase64String(Encoding.UTF8.GetBytes("Árvíztűrő tükörfúrógép"));
        var result=RigEditorBridge.DecodePayload(quoted?JsonSerializer.Serialize(encoded):encoded);
        Assert.Equal("Árvíztűrő tükörfúrógép",Encoding.UTF8.GetString(result));
    }

    [Fact]
    public void EmptyAndMalformedPayloadsFail()
    {
        Assert.Throws<InvalidDataException>(()=>RigEditorBridge.DecodePayload(null));
        Assert.Throws<InvalidDataException>(()=>RigEditorBridge.DecodePayload("\"\""));
        Assert.Throws<FormatException>(()=>RigEditorBridge.DecodePayload("!"));
    }

    [Fact]
    public void EditorLoadPreservesAuthoredFrameCount()
    {
        var rig=new Rig3DPose{Frames=[new(){Name="Kezdő helyzet"},new(){Name="Emelés"}]};
        var command=RigEditorBridge.LoadRig(rig);
        const string prefix="window.loadRigBase64('";
        Assert.StartsWith(prefix,command);
        using var json=JsonDocument.Parse(Convert.FromBase64String(command[prefix.Length..^2]));
        Assert.Equal(2,json.RootElement.GetProperty("frames").GetArrayLength());
        Assert.Equal(2,rig.Frames.Count);
    }

    [Theory]
    [InlineData(-5,0)]
    [InlineData(1,1)]
    [InlineData(100,1)]
    public void DraftRestoreClampsFrameIndex(int index,int expected)
    {
        var rig=new Rig3DPose{Frames=[new(),new()]};
        Assert.EndsWith("',"+expected+")",RigEditorBridge.RestoreDraft(rig,index));
    }
}
