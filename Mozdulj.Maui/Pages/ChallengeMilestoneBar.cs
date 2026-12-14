using Microsoft.Maui.Graphics;

namespace Mozdulj.Maui.Pages;

/// <summary>One continuous progress track; filled markers show permanent earned tiers.</summary>
internal sealed class ChallengeMilestoneBar(int target,int current,IReadOnlyList<int> thresholds,int earned):IDrawable
{
    public void Draw(ICanvas canvas,RectF rect)
    {
        var left=rect.Left+8;var right=rect.Right-8;var y=rect.Center.Y;
        var width=Math.Max(0,right-left);
        canvas.StrokeSize=6;canvas.StrokeLineCap=LineCap.Round;
        canvas.StrokeColor=UI.Outline;canvas.DrawLine(left,y,right,y);
        canvas.StrokeColor=UI.Purple;
        var fraction=(float)Math.Clamp(current/(double)Math.Max(1,target),0,1);
        if(fraction>0)canvas.DrawLine(left,y,left+fraction*width,y);
        for(int i=0;i<thresholds.Count;i++)
        {
            var x=left+(float)Math.Clamp(thresholds[i]/(double)Math.Max(1,target),0,1)*width;
            canvas.FillColor=i<earned?UI.Purple:UI.CardColor;canvas.FillCircle(x,y,6);
            canvas.StrokeSize=2;canvas.StrokeColor=UI.Purple;canvas.DrawCircle(x,y,6);
        }
    }
}
