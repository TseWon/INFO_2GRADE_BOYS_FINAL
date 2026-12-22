public class CampaignAudit{
 public static string Run(){
 UnityEditor.AssetDatabase.Refresh();
 return FacilityEscape.Editor.MultiEscapeCampaignChecks.Run();
 }}
