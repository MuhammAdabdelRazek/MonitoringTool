namespace MonitoringTool.Core;

// A query is independent of the connection and of any visual tab.
// SQL is configuration, never executed by Phase 3.
public sealed class QueryDefinition
{
 public string Id { get; set; } = "";
 public string Name { get; set; } = "";
 public string Sql { get; set; } = "";
 public List<ResultColumnDefinition> Columns { get; set; } = new();
}
public sealed class ResultColumnDefinition
{
 public string SourceName { get; set; } = "";
 public string Label { get; set; } = "";
 public string DataType { get; set; } = "Text"; // Text, Number, DateTime, Boolean
 public bool Visible { get; set; } = true;
 public string Role { get; set; } = "None"; // None, Label, Value, Time, Category, Identity
}
public sealed class VisualizationDefinition
{
 public string Kind { get; set; } = "Table"; // Table, Line, Bar, Both
 public string XColumn { get; set; } = "";
 public string YColumn { get; set; } = "";
}
public sealed class AlarmRuleDefinition
{
 public string Id { get; set; } = "";
 public string Column { get; set; } = "";
 public string Operator { get; set; } = "GreaterThan";
 public double Threshold { get; set; }
 public string Sound { get; set; } = "Default";
}
public static class QueryConfigurationValidator
{
 public static void Validate(MonitoringConfiguration config, List<string> errors)
 {
  if(config.Queries is null){errors.Add("Query definitions list must not be null.");return;}
  if(config.Queries.Any(q=>q is null)){errors.Add("Null query definition.");return;}
  if(config.Queries.Any(q=>string.IsNullOrWhiteSpace(q.Id)||string.IsNullOrWhiteSpace(q.Name)))errors.Add("Query IDs and names are required.");
  if(config.Queries.Select(q=>q.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=config.Queries.Count)errors.Add("Duplicate query IDs.");
  foreach(var query in config.Queries)
  {
   if(query.Columns is null){errors.Add($"Query {query.Id}: columns must not be null.");continue;}
   if(query.Columns.Any(c=>c is null)){errors.Add($"Query {query.Id}: null column.");continue;}
   if(query.Columns.Any(c=>string.IsNullOrWhiteSpace(c.SourceName)||!new[]{"Text","Number","DateTime","Boolean"}.Contains(c.DataType)))errors.Add($"Query {query.Id}: invalid column mapping.");
   if(query.Columns.Select(c=>c.SourceName).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=query.Columns.Count)errors.Add($"Query {query.Id}: duplicate columns.");
  }
  foreach(var tab in config.Tabs)
  {
   if(string.IsNullOrWhiteSpace(tab.QueryDefinitionId))continue; // unconfigured tabs are valid
   var query=config.Queries.FirstOrDefault(q=>string.Equals(q.Id,tab.QueryDefinitionId,StringComparison.OrdinalIgnoreCase));
   if(query is null){errors.Add($"Tab {tab.Id}: unknown query definition.");continue;}
   var cols=query.Columns ?? new();
   bool Has(string name)=>cols.Any(c=>string.Equals(c.SourceName,name,StringComparison.OrdinalIgnoreCase));
   if(tab.Visualization is null){errors.Add($"Tab {tab.Id}: missing visualization.");continue;}
   if(!new[]{"Table","Line","Bar","Both"}.Contains(tab.Visualization.Kind))errors.Add($"Tab {tab.Id}: invalid visualization.");
   if(tab.Visualization.Kind is "Line" or "Bar" or "Both")
   {
    if(!Has(tab.Visualization.XColumn)||!Has(tab.Visualization.YColumn))errors.Add($"Tab {tab.Id}: chart axes must map to query columns.");
    if(!cols.Any(c=>string.Equals(c.SourceName,tab.Visualization.YColumn,StringComparison.OrdinalIgnoreCase)&&c.DataType=="Number"))errors.Add($"Tab {tab.Id}: chart Y column must be numeric.");
   }
   if(tab.AlarmRules is null){errors.Add($"Tab {tab.Id}: alarm rules missing.");continue;}
   if(!tab.AlarmEnabled)continue; // display-only queries need no numeric column or threshold
   if(tab.AlarmRules.Count==0)errors.Add($"Tab {tab.Id}: enabled alarm needs at least one rule.");
   foreach(var rule in tab.AlarmRules)
   {
    if(rule is null || !cols.Any(c=>string.Equals(c.SourceName,rule.Column,StringComparison.OrdinalIgnoreCase)&&c.DataType=="Number"))errors.Add($"Tab {tab.Id}: alarm column must be mapped numeric.");
    if(rule is null || !new[]{"GreaterThan","GreaterOrEqual","LessThan","LessOrEqual","Equal","NotEqual"}.Contains(rule.Operator)||!double.IsFinite(rule.Threshold))errors.Add($"Tab {tab.Id}: invalid alarm rule.");
   }
  }
 }
}
