import React, { useState } from 'react';
import { KeyRound } from 'lucide-react';
import { useChangePasswordMutation, useCurrentUserQuery } from '../redux/api/auth/authApiSlice';
import { getErrorMessage } from '../utils/errorHelpers';

export const AccountSecurityPage: React.FC = () => {
  const { data: session } = useCurrentUserQuery();
  const [changePassword, { isLoading }] = useChangePasswordMutation();

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [newSecurityKey, setNewSecurityKey] = useState('');
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    try {
      const res = await changePassword({
        currentPassword,
        newPassword,
        newSecurityKey: newSecurityKey || undefined,
      }).unwrap();
      setCurrentPassword('');
      setNewPassword('');
      setNewSecurityKey('');
      setFeedback({ type: 'ok', text: res.message });
    } catch (err) {
      setFeedback({ type: 'err', text: getErrorMessage(err, 'Failed to change password.') });
    }
  };

  return (
    <div className="max-w-xl mx-auto space-y-6">
      <div>
        <h2 className="text-2xl font-bold text-white tracking-tight">Account Security</h2>
        <p className="text-xs text-slate-400">
          Signed in as <strong className="text-slate-200">{session?.user?.email}</strong> ({session?.user?.role})
        </p>
      </div>

      {feedback && (
        <div
          className={`px-4 py-3 rounded-xl text-xs border ${
            feedback.type === 'ok'
              ? 'bg-emerald-950/60 border-emerald-700/60 text-emerald-200'
              : 'bg-red-950/60 border-red-700/60 text-red-200'
          }`}
        >
          {feedback.text}
        </div>
      )}

      <form onSubmit={handleSubmit} className="bg-slate-900 border border-slate-800 rounded-xl p-6 space-y-4">
        <div>
          <label className="block text-xs font-medium text-slate-300 mb-1">Current Password</label>
          <input
            type="password"
            required
            value={currentPassword}
            onChange={(e) => setCurrentPassword(e.target.value)}
            className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
          />
        </div>

        <div>
          <label className="block text-xs font-medium text-slate-300 mb-1">New Password (min 8 chars)</label>
          <input
            type="password"
            required
            minLength={8}
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
          />
        </div>

        <div>
          <label className="block text-xs font-medium text-slate-300 mb-1">
            Rotate Security Key (optional)
          </label>
          <input
            type="text"
            value={newSecurityKey}
            onChange={(e) => setNewSecurityKey(e.target.value)}
            placeholder="Leave blank to keep current security key"
            className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-sm text-white focus:outline-none focus:border-indigo-500"
          />
        </div>

        <button
          type="submit"
          disabled={isLoading}
          className="inline-flex items-center gap-2 px-5 py-2.5 rounded-lg text-xs font-semibold bg-indigo-600 hover:bg-indigo-500 text-white cursor-pointer"
        >
          <KeyRound className="w-4 h-4" />
          {isLoading ? 'Updating...' : 'Update Credentials'}
        </button>
      </form>
    </div>
  );
};
