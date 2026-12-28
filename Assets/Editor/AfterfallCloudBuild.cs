namespace Afterfall.CloudBuild
{
    /// <summary>
    /// Pre-export hook for Unity Build Automation (cloud): configures the project and generates the scene,
    /// so no one needs to run the editor menus by hand.
    /// Pre-Export method: Afterfall.CloudBuild.AfterfallCloudBuild.PreExport
    /// </summary>
    public static class AfterfallCloudBuild
    {
        public static void PreExport()
        {
            Afterfall.Editor.AfterfallProjectSetup.ConfigureProjectForAndroid();
            Afterfall.Editor.AfterfallPrototypeSceneBuilder.BuildPrototypeSceneAndAssets();
        }
    }
}
