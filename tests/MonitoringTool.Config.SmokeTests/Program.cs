using MonitoringTool.Core;
var path=Path.Combine(Path.GetTempPath(),"monitoringtool-config-test-"+Guid.NewGuid().ToString("N"),"settings.json");
try
{
 var store=new ConfigurationStore(path);
 var draft=store.CreateDraft();
 draft.Theme="Soft Gray";
 draft.Connections.Add(new ConnectionProfile{Id="operations",DisplayName="Operations",Host="example.invalid",Port=1521,ServiceName="DEMO",Username="demo_user"});
 draft.Tabs.Add(new TabConfiguration{Id="sr",Title="SR Overview",Group="SR Operations",ConnectionProfileId="operations",QueryReference="query:sr",ExecutionMode="Scheduled",IntervalSeconds=300});
 store.Apply(draft);
 if(store.Load().Theme!="Soft Gray")throw new Exception("Apply failed");
 var bad=store.CreateDraft();bad.Tabs[0].ConnectionProfileId="missing";
 if(ConfigurationValidator.Validate(bad).Count==0)throw new Exception("Validation failed");
 var second=store.CreateDraft();second.Theme="Warm Sand";store.Apply(second);
 store.Rollback();
 if(store.Load().Theme!="Soft Gray")throw new Exception("Rollback failed");

 // Arbitrary result schemas: no fixed VALUE or THRESHOLD columns.
 var flexible=store.CreateDraft();
 flexible.Queries.Add(new QueryDefinition{Id="details",Name="Detail rows",Columns=new(){new ResultColumnDefinition{SourceName="SR_NUMBER",DataType="Text"},new ResultColumnDefinition{SourceName="STATUS",DataType="Text"}}});
 flexible.Tabs.Add(new TabConfiguration{Id="details-tab",Title="Details",Group="SR Operations",ConnectionProfileId="operations",QueryDefinitionId="details",Visualization=new VisualizationDefinition{Kind="Table"},AlarmEnabled=false});
 flexible.Queries.Add(new QueryDefinition{Id="trend",Name="Trend",Columns=new(){new ResultColumnDefinition{SourceName="SAMPLE_TIME",DataType="DateTime"},new ResultColumnDefinition{SourceName="TOTAL",DataType="Number"}}});
 flexible.Tabs.Add(new TabConfiguration{Id="trend-tab",Title="Trend",Group="SR Operations",ConnectionProfileId="operations",QueryDefinitionId="trend",Visualization=new VisualizationDefinition{Kind="Line",XColumn="SAMPLE_TIME",YColumn="TOTAL"},AlarmEnabled=false});
 flexible.Queries.Add(new QueryDefinition{Id="alarm-query",Name="Alarm query",Columns=new(){new ResultColumnDefinition{SourceName="TOTAL",DataType="Number"}}});
 flexible.Tabs.Add(new TabConfiguration{Id="alarm-tab",Title="Alarm",Group="Actions",ConnectionProfileId="operations",QueryDefinitionId="alarm-query",Visualization=new VisualizationDefinition{Kind="Table"},AlarmEnabled=true,AlarmRules=new(){new AlarmRuleDefinition{Id="rule1",Column="TOTAL",Operator="GreaterThan",Threshold=10,Sound="Default"}}});
 if(ConfigurationValidator.Validate(flexible).Count!=0)throw new Exception("Flexible query validation failed: "+string.Join("; ",ConfigurationValidator.Validate(flexible)));
 store.Apply(flexible);
 if(store.Load().Queries.Count!=3)throw new Exception("Query definitions not persisted");
 var invalid=store.CreateDraft();invalid.Tabs.Last().AlarmRules[0].Column="STATUS";
 if(ConfigurationValidator.Validate(invalid).Count==0)throw new Exception("Invalid alarm mapping accepted");
 Console.WriteLine("PASS: independent query definitions, table-only, chart-only, optional alarm, persistence and invalid mapping rejection");
 Console.WriteLine("PASS: JSON apply, validation, backup and rollback");
}
finally {var dir=Path.GetDirectoryName(path)!;if(Directory.Exists(dir))Directory.Delete(dir,true);}
