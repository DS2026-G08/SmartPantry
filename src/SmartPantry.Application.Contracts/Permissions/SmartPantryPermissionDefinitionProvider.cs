using SmartPantry.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace SmartPantry.Permissions;

public class SmartPantryPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(SmartPantryPermissions.GroupName);

        myGroup.AddPermission(SmartPantryPermissions.IntegrationMetrics.Default, L("Permission:IntegrationMetrics"));


        var productsPermission = myGroup.AddPermission(SmartPantryPermissions.Products.Default, L("Permission:Products"));
        productsPermission.AddChild(SmartPantryPermissions.Products.Edit, L("Permission:Products.Edit"));
        productsPermission.AddChild(SmartPantryPermissions.Products.Delete, L("Permission:Products.Delete"));
        //Define your own permissions here. Example:
        //myGroup.AddPermission(SmartPantryPermissions.MyPermission1, L("Permission:MyPermission1"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SmartPantryResource>(name);
    }
}
