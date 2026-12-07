using System.Collections.Immutable;

namespace JoistDetailer.Workspace;

/// <summary>Searches the commands actually registered by a host; it never executes a command.</summary>
public sealed record SearchableCommand(string Id,string Title,string Path,string Shortcut="",string Aliases="",bool Enabled=true);
public static class CommandSearch
{
    public static ImmutableArray<SearchableCommand> Find(IEnumerable<SearchableCommand> commands,string? query,int limit=100)
    {
        if(limit is <1 or >1000)throw new ArgumentOutOfRangeException(nameof(limit));
        var words=Words(query??"");
        return commands.Select((command,index)=>(command,index,score:Score(command,words)))
            .Where(x=>x.score>=0).OrderBy(x=>x.score).ThenBy(x=>x.index).Take(limit).Select(x=>x.command).ToImmutableArray();
    }
    private static string[] Words(string text)=>text.ToLowerInvariant().Split([' ','\t','\r','\n','/','→','…','_','-'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
    private static int Score(SearchableCommand command,string[] words)
    {
        if(words.Length==0)return 0;
        var title=Words(command.Title);var titleText=string.Join(' ',title);var query=string.Join(' ',words);
        if(titleText==query)return 0;
        if(titleText.StartsWith(query,StringComparison.Ordinal))return 1;
        if(words.All(w=>title.Any(t=>t.StartsWith(w,StringComparison.Ordinal))))return 2;
        var all=Words(command.Title+" "+command.Path+" "+command.Aliases+" "+command.Shortcut);
        return words.All(w=>all.Any(t=>t.Contains(w,StringComparison.Ordinal)))?3:-1;
    }
}
