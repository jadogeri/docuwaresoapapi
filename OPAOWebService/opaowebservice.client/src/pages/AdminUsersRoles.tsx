import React, { useState } from 'react';
import {
  KeyRound,
  Plus,
  Shield,
  Trash2,
  UserCheck,
  UserPlus,
  UserX,
  X,
} from 'lucide-react';
import {
  useAdminResetPasswordMutation,
  useAssignUserRoleMutation,
  useCreateRoleMutation,
  useCreateUserMutation,
  useDeleteRoleMutation,
  useDeleteUserMutation,
  useGetRolesQuery,
  useGetUsersQuery,
  useUpdateUserStatusMutation,
} from '../redux/api/admin/adminApiSlice';
import { getErrorMessage } from '../utils/errorHelpers';
import type { User } from '../types/models';

export const AdminUsersRolesPage: React.FC = () => {
  const [activeTab, setActiveTab] = useState<'users' | 'roles'>('users');
  const { data: users = [], isLoading: loadingUsers } = useGetUsersQuery();
  const { data: roles = [], isLoading: loadingRoles } = useGetRolesQuery();

  const [createUser, { isLoading: creatingUser }] = useCreateUserMutation();
  const [deleteUser] = useDeleteUserMutation();
  const [updateUserStatus] = useUpdateUserStatusMutation();
  const [adminResetPassword, { isLoading: resettingPassword }] = useAdminResetPasswordMutation();
  const [assignUserRole] = useAssignUserRoleMutation();
  const [createRole, { isLoading: creatingRole }] = useCreateRoleMutation();
  const [deleteRole] = useDeleteRoleMutation();

  const [banner, setBanner] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  // Create User Form
  const [newEmail, setNewEmail] = useState('');
  const [newUsername, setNewUsername] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [newSecurityKey, setNewSecurityKey] = useState('');
  const [newUserRole, setNewUserRole] = useState('Viewer');

  // Create Role Form
  const [roleName, setRoleName] = useState('');
  const [roleDesc, setRoleDesc] = useState('');
  const [rolePerms, setRolePerms] = useState('logs:read,audit:read');

  // Reset Password Modal
  const [resetTarget, setResetTarget] = useState<User | null>(null);
  const [resetNewPass, setResetNewPass] = useState('');
  const [resetNewKey, setResetNewKey] = useState('');

  const showFeedback = (type: 'ok' | 'err', text: string) => {
    setBanner({ type, text });
    setTimeout(() => setBanner(null), 5000);
  };

  const handleCreateUser = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await createUser({
        email: newEmail,
        username: newUsername || undefined,
        password: newPassword,
        securityKey: newSecurityKey,
        role: newUserRole,
      }).unwrap();
      setNewEmail('');
      setNewUsername('');
      setNewPassword('');
      setNewSecurityKey('');
      showFeedback('ok', 'User account created successfully.');
    } catch (err) {
      showFeedback('err', getErrorMessage(err, 'Failed to create user.'));
    }
  };

  const handleToggleActive = async (user: User) => {
    try {
      const res = await updateUserStatus({ id: Number(user.id), isActive: !user.isActive }).unwrap();
      showFeedback('ok', res.message);
    } catch (err) {
      showFeedback('err', getErrorMessage(err, 'Failed to update user status.'));
    }
  };

  const handleRoleChange = async (user: User, role: string) => {
    try {
      const res = await assignUserRole({ id: Number(user.id), role }).unwrap();
      showFeedback('ok', res.message);
    } catch (err) {
      showFeedback('err', getErrorMessage(err, 'Failed to update role.'));
    }
  };

  const handleDeleteUser = async (user: User) => {
    if (!window.confirm(`Permanently delete user ${user.email}?`)) return;
    try {
      const res = await deleteUser(Number(user.id)).unwrap();
      showFeedback('ok', res.message);
    } catch (err) {
      showFeedback('err', getErrorMessage(err, 'Failed to delete user.'));
    }
  };

  const handleAdminResetPassword = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!resetTarget) return;
    try {
      const res = await adminResetPassword({
        id: Number(resetTarget.id),
        body: {
          newPassword: resetNewPass,
          newSecurityKey: resetNewKey || undefined,
          mustChangePassword: true,
        },
      }).unwrap();
      setResetTarget(null);
      setResetNewPass('');
      setResetNewKey('');
      showFeedback('ok', res.message);
    } catch (err) {
      showFeedback('err', getErrorMessage(err, 'Failed to reset user password.'));
    }
  };

  const handleCreateRole = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await createRole({ name: roleName, description: roleDesc, permissions: rolePerms }).unwrap();
      setRoleName('');
      setRoleDesc('');
      showFeedback('ok', 'Custom role created.');
    } catch (err) {
      showFeedback('err', getErrorMessage(err, 'Failed to create role.'));
    }
  };

  const handleDeleteRole = async (id: number, name: string) => {
    if (!window.confirm(`Delete custom role "${name}"?`)) return;
    try {
      const res = await deleteRole(id).unwrap();
      showFeedback('ok', res.message);
    } catch (err) {
      showFeedback('err', getErrorMessage(err, 'Failed to delete role.'));
    }
  };

  return (
    <div className="max-w-7xl mx-auto space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h2 className="text-2xl font-bold text-white tracking-tight">Root User &amp; Role Administration</h2>
          <p className="text-xs text-slate-400">
            Create, disable, or delete users, reset user passwords, create custom roles, and elevate privileges
          </p>
        </div>

        <div className="inline-flex rounded-lg bg-slate-900 p-1 border border-slate-800">
          <button
            onClick={() => setActiveTab('users')}
            className={`px-4 py-1.5 text-xs font-semibold rounded-md transition cursor-pointer ${
              activeTab === 'users' ? 'bg-indigo-600 text-white' : 'text-slate-400 hover:text-white'
            }`}
          >
            Users ({users.length})
          </button>
          <button
            onClick={() => setActiveTab('roles')}
            className={`px-4 py-1.5 text-xs font-semibold rounded-md transition cursor-pointer ${
              activeTab === 'roles' ? 'bg-indigo-600 text-white' : 'text-slate-400 hover:text-white'
            }`}
          >
            Roles ({roles.length})
          </button>
        </div>
      </div>

      {banner && (
        <div
          className={`px-4 py-3 rounded-xl text-xs border ${
            banner.type === 'ok'
              ? 'bg-emerald-950/60 border-emerald-700/60 text-emerald-200'
              : 'bg-red-950/60 border-red-700/60 text-red-200'
          }`}
        >
          {banner.text}
        </div>
      )}

      {activeTab === 'users' ? (
        <div className="space-y-6">
          {/* Create User Form */}
          <form
            onSubmit={handleCreateUser}
            className="bg-slate-900 border border-slate-800 rounded-xl p-5 space-y-4"
          >
            <h3 className="text-sm font-bold text-white flex items-center gap-2">
              <UserPlus className="w-4 h-4 text-indigo-400" />
              Create New User Account
            </h3>
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3">
              <input
                type="email"
                required
                value={newEmail}
                onChange={(e) => setNewEmail(e.target.value)}
                placeholder="Email (e.g. jane@opao.local)"
                className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
              <input
                type="text"
                value={newUsername}
                onChange={(e) => setNewUsername(e.target.value)}
                placeholder="Username (optional)"
                className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
              <input
                type="password"
                required
                minLength={8}
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                placeholder="Initial Password (min 8)"
                className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
              <input
                type="text"
                required
                minLength={4}
                value={newSecurityKey}
                onChange={(e) => setNewSecurityKey(e.target.value)}
                placeholder="Initial Security Key"
                className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
              <select
                value={newUserRole}
                onChange={(e) => setNewUserRole(e.target.value)}
                className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              >
                {roles.map((r) => (
                  <option key={r.id} value={r.name}>
                    {r.name}
                  </option>
                ))}
              </select>
            </div>
            <button
              type="submit"
              disabled={creatingUser}
              className="inline-flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-semibold bg-indigo-600 hover:bg-indigo-500 text-white cursor-pointer"
            >
              <Plus className="w-3.5 h-3.5" />
              {creatingUser ? 'Creating...' : 'Create User'}
            </button>
          </form>

          {/* Users Table */}
          <div className="bg-slate-900 border border-slate-800 rounded-xl overflow-hidden">
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead className="bg-slate-950/80 text-slate-400 uppercase text-[11px] border-b border-slate-800">
                  <tr>
                    <th className="px-4 py-3">User</th>
                    <th className="px-4 py-3">Status</th>
                    <th className="px-4 py-3">Assigned Role / Privilege</th>
                    <th className="px-4 py-3">Created</th>
                    <th className="px-4 py-3 text-right">Root Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-800">
                  {loadingUsers ? (
                    <tr>
                      <td colSpan={5} className="px-4 py-8 text-center text-slate-400">
                        Loading users...
                      </td>
                    </tr>
                  ) : (
                    users.map((u) => (
                      <tr key={u.id} className="hover:bg-slate-800/40">
                        <td className="px-4 py-3">
                          <div className="font-semibold text-white">{u.username}</div>
                          <div className="text-slate-400 text-[11px]">{u.email}</div>
                        </td>
                        <td className="px-4 py-3">
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                              u.isActive
                                ? 'bg-emerald-500/20 text-emerald-300'
                                : 'bg-red-500/20 text-red-300'
                            }`}
                          >
                            {u.isActive ? 'Active' : 'Disabled'}
                          </span>
                        </td>
                        <td className="px-4 py-3">
                          <select
                            value={u.role}
                            onChange={(e) => handleRoleChange(u, e.target.value)}
                            className="bg-slate-950 border border-slate-700 rounded-md px-2.5 py-1 text-xs text-slate-100 focus:outline-none focus:border-indigo-500"
                          >
                            {roles.map((r) => (
                              <option key={r.id} value={r.name}>
                                {r.name}
                              </option>
                            ))}
                          </select>
                        </td>
                        <td className="px-4 py-3 text-slate-400 whitespace-nowrap">
                          {new Date(u.createdAt).toLocaleDateString()}
                        </td>
                        <td className="px-4 py-3 text-right space-x-2 whitespace-nowrap">
                          <button
                            onClick={() => setResetTarget(u)}
                            className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-slate-800 hover:bg-indigo-600 text-slate-200 hover:text-white transition cursor-pointer"
                            title="Reset User Password"
                          >
                            <KeyRound className="w-3 h-3" /> Reset PW
                          </button>
                          <button
                            onClick={() => handleToggleActive(u)}
                            className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-md transition cursor-pointer ${
                              u.isActive
                                ? 'bg-amber-500/20 hover:bg-amber-500/30 text-amber-300'
                                : 'bg-emerald-500/20 hover:bg-emerald-500/30 text-emerald-300'
                            }`}
                          >
                            {u.isActive ? <UserX className="w-3 h-3" /> : <UserCheck className="w-3 h-3" />}
                            {u.isActive ? 'Disable' : 'Enable'}
                          </button>
                          <button
                            onClick={() => handleDeleteUser(u)}
                            className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-red-500/20 hover:bg-red-600 text-red-300 hover:text-white transition cursor-pointer"
                            title="Delete User"
                          >
                            <Trash2 className="w-3 h-3" /> Delete
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      ) : (
        <div className="space-y-6">
          {/* Create Role Form */}
          <form
            onSubmit={handleCreateRole}
            className="bg-slate-900 border border-slate-800 rounded-xl p-5 space-y-4"
          >
            <h3 className="text-sm font-bold text-white flex items-center gap-2">
              <Shield className="w-4 h-4 text-amber-400" />
              Create Custom Role
            </h3>
            <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
              <input
                type="text"
                required
                minLength={2}
                value={roleName}
                onChange={(e) => setRoleName(e.target.value)}
                placeholder="Role Name (e.g. SeniorAuditor)"
                className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
              <input
                type="text"
                value={roleDesc}
                onChange={(e) => setRoleDesc(e.target.value)}
                placeholder="Description"
                className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
              <input
                type="text"
                value={rolePerms}
                onChange={(e) => setRolePerms(e.target.value)}
                placeholder="Permissions (comma-separated)"
                className="bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
            </div>
            <button
              type="submit"
              disabled={creatingRole}
              className="inline-flex items-center gap-2 px-4 py-2 rounded-lg text-xs font-semibold bg-indigo-600 hover:bg-indigo-500 text-white cursor-pointer"
            >
              <Plus className="w-3.5 h-3.5" />
              {creatingRole ? 'Creating...' : 'Create Role'}
            </button>
          </form>

          {/* Roles List */}
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {loadingRoles ? (
              <p className="text-xs text-slate-400">Loading roles...</p>
            ) : (
              roles.map((r) => (
                <div
                  key={r.id}
                  className="bg-slate-900 border border-slate-800 rounded-xl p-4 flex items-start justify-between gap-3"
                >
                  <div className="space-y-1">
                    <div className="flex items-center gap-2">
                      <span className="text-sm font-bold text-white">{r.name}</span>
                      {r.isSystem && (
                        <span className="text-[10px] px-2 py-0.5 rounded-full bg-indigo-500/20 text-indigo-300 font-semibold">
                          Built-in
                        </span>
                      )}
                    </div>
                    <p className="text-xs text-slate-400">{r.description || 'No description'}</p>
                    {r.permissions && (
                      <p className="text-[11px] font-mono text-slate-500">{r.permissions}</p>
                    )}
                  </div>
                  {!r.isSystem && (
                    <button
                      onClick={() => handleDeleteRole(r.id, r.name)}
                      className="p-2 rounded-lg text-red-400 hover:bg-red-500/20 transition cursor-pointer"
                      title="Delete Custom Role"
                    >
                      <Trash2 className="w-4 h-4" />
                    </button>
                  )}
                </div>
              ))
            )}
          </div>
        </div>
      )}

      {/* Admin Reset Password Modal */}
      {resetTarget && (
        <div className="fixed inset-0 bg-black/70 backdrop-blur-sm z-50 flex items-center justify-center p-4">
          <form
            onSubmit={handleAdminResetPassword}
            className="bg-slate-900 border border-slate-700 rounded-2xl max-w-md w-full p-6 space-y-4 shadow-2xl"
          >
            <div className="flex items-center justify-between">
              <h3 className="text-base font-bold text-white">Reset Password for {resetTarget.email}</h3>
              <button
                type="button"
                onClick={() => setResetTarget(null)}
                className="text-slate-400 hover:text-white cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
            </div>
            <div>
              <label className="block text-xs font-medium text-slate-300 mb-1">New Password (min 8 chars)</label>
              <input
                type="password"
                required
                minLength={8}
                value={resetNewPass}
                onChange={(e) => setResetNewPass(e.target.value)}
                className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
            </div>
            <div>
              <label className="block text-xs font-medium text-slate-300 mb-1">
                New Security Key (optional)
              </label>
              <input
                type="text"
                value={resetNewKey}
                onChange={(e) => setResetNewKey(e.target.value)}
                placeholder="Leave blank to keep existing key"
                className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-white focus:outline-none focus:border-indigo-500"
              />
            </div>
            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => setResetTarget(null)}
                className="px-4 py-2 rounded-lg text-xs font-medium bg-slate-800 text-slate-300 cursor-pointer"
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={resettingPassword}
                className="px-4 py-2 rounded-lg text-xs font-semibold bg-indigo-600 hover:bg-indigo-500 text-white cursor-pointer"
              >
                {resettingPassword ? 'Resetting...' : 'Confirm Reset'}
              </button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
};
