using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Exercises;

[Collection("Player localization")]
public sealed class CatalogQueryIndexTests
{
    private static readonly HashSet<string> Empty=new(StringComparer.Ordinal);
    private static CatalogLibraryRow[] Rows()=>[
        new(new Exercise{Id="a",Name="Vállnyújtás",EnglishText=new(){Name="Shoulder stretch"},Category="nyújtás",Regions=["váll"]},true,LibraryStatuses.Active),
        new(new Exercise{Id="b",Name="Karkörzés",Category="mobilizálás",Regions=["kar"],Equipment=["gumiszalag"]},true,LibraryStatuses.Disabled),
        new(new Exercise{Id="c",Name="Saját váll",Category="nyújtás",Regions=["vállöv"]},false,LibraryStatuses.Draft)];

    [Theory]
    [InlineData("")]
    [InlineData(" VÁLL ")]
    [InlineData("Shoulder stretch")]
    [InlineData("kar")]
    [InlineData("not found")]
    public void IndexedSearchMatchesExistingPredicateAndOrder(string query)
    {
        var rows=Rows();
        var expected=rows.Where(r=>CatalogSearch.MatchesText(r.Exercise,query))
            .OrderBy(r=>r.Exercise.Category).ThenBy(r=>r.Exercise.DisplayName);
        var actual=new CatalogQueryIndex(rows).Find(new CatalogQuery(Text:query),Empty,Empty);
        Assert.Equal(expected.Select(r=>r.Exercise.Id),actual.Select(r=>r.Exercise.Id));
    }

    [Theory]
    [InlineData(CatalogSource.All,3)]
    [InlineData(CatalogSource.BuiltIn,2)]
    [InlineData(CatalogSource.Custom,1)]
    [InlineData(CatalogSource.Draft,1)]
    [InlineData(CatalogSource.Disabled,1)]
    public void SourcesPreserveExistingSemantics(CatalogSource source,int count)=>
        Assert.Equal(count,new CatalogQueryIndex(Rows()).Find(new CatalogQuery(Source:source),Empty,Empty).Count);

    [Fact]
    public void CombinedFiltersAndLiveFavoritesDoNotRequireIndexRebuild()
    {
        var index=new CatalogQueryIndex(Rows());
        var favorites=new HashSet<string>{"a","b"};
        var query=new CatalogQuery(Category:"nyújtás",Area:"shoulder",Detail:"váll",FavoritesOnly:true,AvailableOnly:true);
        Assert.Equal("a",Assert.Single(index.Find(query,favorites,Empty)).Exercise.Id);
        favorites.Clear();
        Assert.Empty(index.Find(query,favorites,Empty));
    }

    [Fact]
    public void EquipmentChangesDoNotRequireIndexRebuild()
    {
        var index=new CatalogQueryIndex(Rows());
        var query=new CatalogQuery(Source:CatalogSource.Disabled,AvailableOnly:true);
        Assert.Empty(index.Find(query,Empty,Empty));
        Assert.Equal("b",Assert.Single(index.Find(query,Empty,new HashSet<string>{"gumiszalag"})).Exercise.Id);
    }

    [Fact]
    public void RebuildUsesCurrentLanguageForTaxonomy()
    {
        var old=AppLocalization.Language;
        try
        {
            AppLocalization.Apply("en");
            var index=new CatalogQueryIndex(Rows());
            Assert.Equal("c",Assert.Single(index.Find(new CatalogQuery(Text:"Shoulder girdle"),Empty,Empty)).Exercise.Id);
        }
        finally { AppLocalization.Apply(old); }
    }
}
