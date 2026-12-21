namespace BookUs.Services;
// Legacy web and API share membership, lock, audit and last-administrator rules.
public class AccountAdminService(RoleManagementService management)
{
    public Task ChangeAsync(string targetId,string[] requestedRoles,bool locked,string reason)
    {
        if(requestedRoles.Length==0)throw new BusinessException("Chọn ít nhất một vai trò.");
        return management.SetUserAsync(targetId,requestedRoles.Distinct().ToArray(),locked,reason);
    }
}
