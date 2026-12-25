using System.Reflection;
using System.Text.Json;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using Path = System.IO.Path;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;

namespace OoohShiny;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.ramen.ooohshiny";
    public string Name { get; init; } = "oooh shiny";
    public string Author { get; init; } = "ramen";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new("1.0.0");
    public Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "GPL-3.0";
}

// Item mods load before this, and the flea market makes its offers after it
[Injectable(TypePriority = OnLoadOrder.RagfairCallbacks - 1)]
public class OoohShiny(ISptLogger<OoohShiny> logger, TemplateTable templates, ModHelper modHelper) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            string folder = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
            var parts = JsonSerializer.Deserialize<Dictionary<string, string>>(
                File.ReadAllText(Path.Combine(folder, "parts.json")),
                new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;

            int allowed = 0;
            List<string> missing = [];
            foreach ((string id, string name) in parts)
            {
                if (templates.Items.GetValueOrDefault(new MongoId(id))?.Properties is { } properties)
                {
                    properties.CanSellOnRagfair = true;
                    allowed++;
                }
                else
                {
                    missing.Add(name);
                }
            }

            logger.Info($"[oooh shiny] {allowed} parts can be sold on the flea market" +
                (missing.Count > 0 ? $". Not installed: {string.Join(", ", missing)}" : ""));
        }
        catch (Exception ex)
        {
            logger.Error($"[oooh shiny] Couldn't change the flea market: {ex}");
        }

        return Task.CompletedTask;
    }
}
