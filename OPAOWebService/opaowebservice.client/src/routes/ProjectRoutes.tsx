import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { useCurrentUserQuery } from '../redux/api/auth/authApiSlice';
import PrivateRoutes from './PrivateRoutes';
import { LoginPage } from '../pages/Login';
import { ResetPasswordPage } from '../pages/ResetPassword';
import { DashboardPage } from '../pages/Dashboard';
import SoapTesterPage from '../pages/SoapTesterPage';
import ExceptionDashboard from '../pages/Log';
import { AuditTrailPage } from '../pages/AuditTrail';
import { AdminUsersRolesPage } from '../pages/AdminUsersRoles';
import { AccountSecurityPage } from '../pages/AccountSecurity';
import NoPage from '../pages/NoPage';

export default function ProjectRoutes() {
  const { data: session, isLoading } = useCurrentUserQuery();
  const isAuthenticated = !!session?.user;
  const isRoot = session?.user?.role?.toLowerCase() === 'root';

  if (isLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-slate-950 text-slate-400 text-sm">
        Loading OPAOWebService...
      </div>
    );
  }

  return (
    <BrowserRouter>
      <Routes>
        <Route
          path="/login"
          element={isAuthenticated ? <Navigate to="/dashboard" replace /> : <LoginPage />}
        />
        <Route
          path="/reset-password"
          element={isAuthenticated ? <Navigate to="/dashboard" replace /> : <ResetPasswordPage />}
        />

        <Route element={<PrivateRoutes />}>
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/soap-tester" element={<SoapTesterPage />} />
          <Route path="/logs" element={<ExceptionDashboard />} />
          <Route path="/audit" element={<AuditTrailPage />} />
          <Route path="/account" element={<AccountSecurityPage />} />
          <Route
            path="/admin/users"
            element={isRoot ? <AdminUsersRolesPage /> : <Navigate to="/dashboard" replace />}
          />
        </Route>

        <Route
          path="/"
          element={<Navigate to={isAuthenticated ? '/dashboard' : '/login'} replace />}
        />
        <Route path="*" element={<NoPage />} />
      </Routes>
    </BrowserRouter>
  );
}
