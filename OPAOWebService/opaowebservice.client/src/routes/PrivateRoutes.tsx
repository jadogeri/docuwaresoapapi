import { Navigate } from 'react-router-dom';
import { useCurrentUserQuery } from '../redux/api/auth/authApiSlice';
import { AppShell } from '../components/AppShell';

export default function PrivateRoutes() {
  const { data: session, isLoading } = useCurrentUserQuery();

  if (isLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-slate-950 text-slate-400 text-sm">
        Verifying session...
      </div>
    );
  }

  return session?.user ? <AppShell /> : <Navigate to="/login" replace />;
}
