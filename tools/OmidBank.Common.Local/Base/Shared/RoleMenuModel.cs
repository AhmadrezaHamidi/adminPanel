namespace OmidBank.Common.Base.Shared;

/// <summary>One role-to-menu row of a panel user.</summary>
public class RoleMenuModel
{
    public RoleMenuModel()
    {
    }

    public RoleMenuModel(int roleId, bool roleIsActive, string rolePersianTitle, string roleTitle, string url, string menuTitle,
        int? parentId, string iconName, string controllerName, string actionName, bool isRootMenu, bool isInternalMenu)
    {
        RoleId = roleId;
        RoleIsActive = roleIsActive;
        RolePersianTitle = rolePersianTitle;
        RoleTitle = roleTitle;
        Url = url;
        MenuTitle = menuTitle;
        ParentId = parentId;
        IconName = iconName;
        ControllerName = controllerName;
        ActionName = actionName;
        IsRootMenu = isRootMenu;
        IsInternalMenu = isInternalMenu;
    }

    public int RoleId { get; set; }
    public bool RoleIsActive { get; set; }
    public string RolePersianTitle { get; set; }
    public string RoleTitle { get; set; }
    public string Url { get; set; }
    public string MenuTitle { get; set; }
    public int? ParentId { get; set; }
    public string IconName { get; set; }
    public string ControllerName { get; set; }
    public string ActionName { get; set; }
    public bool IsRootMenu { get; set; }
    public bool IsInternalMenu { get; set; }
}
