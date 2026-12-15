using System.Globalization;

namespace Mozdulj.Core;

public sealed record CatalogLibraryRow(Exercise Exercise,bool BuiltIn,string Status);
public enum CatalogSource { All, BuiltIn, Custom, Draft, Disabled }

public sealed record CatalogQuery(string? Text=null,string? Category=null,string? Area=null,string? Detail=null,
    CatalogSource Source=CatalogSource.All,bool FavoritesOnly=false,bool AvailableOnly=false);

/// <summary>Lightweight metadata snapshot. Rebuild when library revision, language or culture changes.
/// No pose copies, rendering, or mutation of the catalog.</summary>
public sealed class CatalogQueryIndex
{
    private sealed record Entry(CatalogLibraryRow Row,string[] SearchFields,HashSet<string> Areas,HashSet<string> Details);
    private readonly Entry[] entries;
    private readonly CompareInfo comparison;

    public CatalogQueryIndex(IEnumerable<CatalogLibraryRow> rows)
    {
        comparison=CultureInfo.CurrentCulture.CompareInfo;
        entries=rows.OrderBy(r=>r.Exercise.Category).ThenBy(r=>r.Exercise.DisplayName)
            .Select(r=>{
                var e=r.Exercise;
                var areas=RegionTaxonomy.AreaIds(e.Regions);
                var fields=new List<string>{e.Name,e.EnglishText?.Name??""};
                fields.AddRange(e.Regions);
                fields.AddRange(e.Regions.Select(RegionTaxonomy.DetailLabel));
                fields.AddRange(areas.Select(RegionTaxonomy.AreaLabel));
                return new Entry(r,fields.ToArray(),areas.ToHashSet(StringComparer.Ordinal),
                    e.Regions.ToHashSet(StringComparer.OrdinalIgnoreCase));
            }).ToArray();
    }

    public List<CatalogLibraryRow> Find(CatalogQuery query,IReadOnlySet<string> favorites,IReadOnlySet<string> equipment)
    {
        var text=query.Text?.Trim()??"";
        return entries.Where(entry=>{
            var row=entry.Row;
            var e=row.Exercise;
            return (query.Category is null||e.Category==query.Category)
                && (query.Area is null||entry.Areas.Contains(query.Area))
                && (query.Detail is null||entry.Details.Contains(query.Detail))
                && (text.Length==0||entry.SearchFields.Any(field=>comparison.IndexOf(field,text,CompareOptions.IgnoreCase)>=0))
                && (!query.FavoritesOnly||favorites.Contains(e.Id))
                && (!query.AvailableOnly||e.Equipment.All(equipment.Contains))
                && (query.Source switch {
                    CatalogSource.All=>true,
                    CatalogSource.BuiltIn=>row.BuiltIn,
                    CatalogSource.Custom=>!row.BuiltIn,
                    CatalogSource.Draft=>row.Status==LibraryStatuses.Draft,
                    CatalogSource.Disabled=>row.Status==LibraryStatuses.Disabled,
                    _=>false
                });
        }).Select(entry=>entry.Row).ToList();
    }
}
