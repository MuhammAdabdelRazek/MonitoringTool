using System.Text.Json;
using System.Text.Json.Serialization;

namespace MonitoringTool.Core;

// Settings contain identifiers and preferences only, NEVER passwords or connection strings.
public sealed class MonitoringConfiguration
{
 public int SchemaVersion { get; set; } = 1;
 public string Theme { get; set; } = "Dark";
 public string Layout { get; set; } = "Compact";
 public List<ConnectionProfile> Connections { get; set; } = new();
 public List<TabConfiguration> Tabs { get; set; } = new();
 public List<QueryDefinition> Queries { get; set; } = new();
}
public sealed class ConnectionProfile
{
 public string Id { get; set; } = "";
 public string DisplayName { get; set; } = "";
 public string Host { get; set; } = "";
 public int Port { get; set; } = 1521;
 public string ServiceName { get; set; } = "";
 public string Username { get; set; } = ""; // Password is intentionally not serialized
 public int ConnectionTimeoutSeconds { get; set; } = 10;
 public int CommandTimeoutSeconds { get; set; } = 30;
 public int MaximumRows { get; set; } = 1000;
}
public sealed class TabConfiguration
{
 public string Id { get; set; } = "";
 public string Title { get; set; } = "";
 public string Group { get; set; } = "";
 public string ConnectionProfileId { get; set; } = "";
 public string QueryReference { get; set; } = ""; // legacy; migrate manually to QueryDefinitionId
 public string QueryDefinitionId { get; set; } = "";
 public VisualizationDefinition Visualization { get; set; } = new();
 public List<AlarmRuleDefinition> AlarmRules { get; set; } = new();
 public string ExecutionMode { get; set; } = "OnDemand";
 public int IntervalSeconds { get; set; } = 300;
 public bool AlarmEnabled { get; set; }
 public string AlarmSound { get; set; } = "Default"; // configuration only; playback later
 public double? AlarmThreshold { get; set; }
}
public static class ConfigurationValidator
{
 public static IReadOnlyList<string> Validate(MonitoringConfiguration? config)
 {
  var errors=new List<string>();
  if(config is null){errors.Add("Configuration is missing.");return errors;}
  if(config.SchemaVersion!=1)errors.Add("Unsupported schema version.");
  if(!new[]{"Dark","Soft Gray","Warm Sand","Light","Graphite","Ocean","Sandstone"}.Contains(config.Theme))errors.Add("Invalid theme.");
  if(!new[]{"Compact","Detailed","Focus","Split"}.Contains(config.Layout))errors.Add("Invalid layout.");
  if(config.Connections is null || config.Tabs is null){errors.Add("Lists must not be null.");return errors;}
  if(config.Connections.Any(x=>x is null) || config.Tabs.Any(x=>x is null)){errors.Add("Null entries are not allowed.");return errors;}
  if(config.Connections.Any(x=>string.IsNullOrWhiteSpace(x.Id)||string.IsNullOrWhiteSpace(x.DisplayName)))errors.Add("Connection IDs and names are required.");
  if(config.Connections.Any(x=>x.Port<1||x.Port>65535))errors.Add("Connection port must be 1-65535.");
  if(config.Connections.Any(x=>x.ConnectionTimeoutSeconds<1||x.ConnectionTimeoutSeconds>60||x.CommandTimeoutSeconds<1||x.CommandTimeoutSeconds>300||x.MaximumRows<1||x.MaximumRows>100000))errors.Add("Invalid connection safety limits (connect 1-60s, command 1-300s, rows 1-100000).");
  if(config.Connections.Select(x=>x.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=config.Connections.Count)errors.Add("Duplicate connection IDs.");
  if(config.Tabs.Any(x=>string.IsNullOrWhiteSpace(x.Id)||string.IsNullOrWhiteSpace(x.Title)||string.IsNullOrWhiteSpace(x.Group)))errors.Add("Tab IDs, titles and groups are required.");
  if(config.Tabs.Select(x=>x.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=config.Tabs.Count)errors.Add("Duplicate tab IDs.");
  var assignedQueryIds=config.Tabs.Where(t=>!string.IsNullOrWhiteSpace(t.QueryDefinitionId)).Select(t=>t.QueryDefinitionId).ToList();
  if(assignedQueryIds.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=assignedQueryIds.Count)errors.Add("Each tab must own a different query definition.");
  var ids=new HashSet<string>(config.Connections.Select(x=>x.Id),StringComparer.OrdinalIgnoreCase);
  foreach(var tab in config.Tabs)
  {
   if(!string.IsNullOrWhiteSpace(tab.ConnectionProfileId) && !ids.Contains(tab.ConnectionProfileId))errors.Add($"Tab {tab.Id}: unknown connection profile.");
   if(tab.ExecutionMode is not ("OnDemand" or "Scheduled"))errors.Add($"Tab {tab.Id}: invalid execution mode.");
   if(tab.AlarmThreshold is double threshold && (!double.IsFinite(threshold) || threshold<0))errors.Add($"Tab {tab.Id}: invalid alarm threshold.");
   if(tab.ExecutionMode=="Scheduled" && (tab.IntervalSeconds<30 || tab.IntervalSeconds>86400))errors.Add($"Tab {tab.Id}: interval must be 30-86400 seconds.");
  }
  QueryConfigurationValidator.Validate(config,errors);
  return errors;
 }
}
public sealed class ConfigurationStore
{
 private readonly string _path;
 private readonly JsonSerializerOptions _options=new(){WriteIndented=true,PropertyNameCaseInsensitive=false};
 public ConfigurationStore(string path) => _path=Path.GetFullPath(path);
 public MonitoringConfiguration Load()
 {
  if(!File.Exists(_path))return new MonitoringConfiguration();
  var value=JsonSerializer.Deserialize<MonitoringConfiguration>(File.ReadAllText(_path),_options);
  EnsureValid(value);
  return value!;
 }
 public MonitoringConfiguration CreateDraft() => JsonSerializer.Deserialize<MonitoringConfiguration>(JsonSerializer.Serialize(Load(),_options),_options)!;
 public void Apply(MonitoringConfiguration draft)
 {
  EnsureValid(draft);
  Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
  var tmp=_path+".tmp";
  try
  {
   using(var stream=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None))
   {
    JsonSerializer.Serialize(stream,draft,_options);
    stream.Flush(true);
   }
   if(File.Exists(_path))File.Replace(tmp,_path,_path+".bak");
   else File.Move(tmp,_path);
  }
  finally {if(File.Exists(tmp))File.Delete(tmp);}
 }
 public void Rollback()
 {
  var backup=_path+".bak";
  if(!File.Exists(backup))throw new InvalidOperationException("No previous applied configuration exists.");
  var previous=JsonSerializer.Deserialize<MonitoringConfiguration>(File.ReadAllText(backup),_options);
  EnsureValid(previous);
  // Swap current and backup atomically when both exist.
  if(File.Exists(_path))File.Replace(backup,_path,_path+".rollback");
  else File.Move(backup,_path);
 }
 private static void EnsureValid(MonitoringConfiguration? value)
 {
  var errors=ConfigurationValidator.Validate(value);
  if(errors.Count>0)throw new InvalidDataException(string.Join("; ",errors));
 }
}
