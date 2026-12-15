namespace Mozdulj.Core;

public sealed class Rig3DCamera
{
    public float Azimuth { get; set; } = .58f;
    public float Elevation { get; set; } = .34f;
    public float Distance { get; set; } = 3.55f;
    public float[] Target { get; set; } = [0,.72f,0];
}
