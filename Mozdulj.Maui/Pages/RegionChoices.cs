using Mozdulj.Core;

namespace Mozdulj.Maui.Pages;

/// <summary>Compact grouped preferences. Groups can be selected together;
/// individual chips remain visible, so selection is never hidden.</summary>
internal static class RegionChoices
{
    public static View Create(IEnumerable<Exercise> exercises,List<string> selected)
    {
        var normalized=RegionTaxonomy.NormalizeFocus(selected);
        selected.Clear();selected.AddRange(normalized);
        var root=new VerticalStackLayout{Spacing=12};
        foreach(var group in new[]{"upper","lower","full"})
        {
            var ids=RegionTaxonomy.Areas.Where(a=>a.Group==group).Select(a=>a.Id).ToList();
            if(group=="full")
            {
                root.Children.Add(ChoiceChips.Create(ids,selected,label:RegionTaxonomy.AreaLabel));
                continue;
            }
            var refreshers=new List<Action>();
            var heading=UI.Label(RegionTaxonomy.GroupLabel(group),15,true);
            heading.VerticalOptions=LayoutOptions.Center;
            var count=UI.Label("",12,color:UI.Muted);
            count.VerticalOptions=LayoutOptions.Center;
            var all=UI.SubtleAction("");
            void RefreshCount()
            {
                int n=ids.Count(selected.Contains);
                count.Text=$"{n}/{ids.Count}";
                all.Text=AppLocalization.Text(n==ids.Count?"ClearGroup":"SelectGroup");
            }
            var header=new Grid{ColumnSpacing=6,ColumnDefinitions={
                new ColumnDefinition{Width=GridLength.Star},
                new ColumnDefinition{Width=GridLength.Auto},
                new ColumnDefinition{Width=GridLength.Auto}}};
            header.Add(heading,0,0);header.Add(count,1,0);header.Add(all,2,0);
            root.Children.Add(header);
            root.Children.Add(ChoiceChips.Create(ids,selected,a=>refreshers.AddRange(a),
                RegionTaxonomy.AreaLabel,RefreshCount));
            all.Clicked+=(_,_)=>{
                var turnOn=ids.Any(id=>!selected.Contains(id));
                selected.RemoveAll(ids.Contains);
                if(turnOn)selected.AddRange(ids);
                foreach(var refresh in refreshers)refresh();
                RefreshCount();
            };
            RefreshCount();
        }
        return root;
    }
}
