import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import Log from '../pages/Log';
import NoPage from '../pages/NoPage';
import PrivateRoutes from './PrivateRoutes';
import { LoginPage } from '../pages/Login';
import { ResetPasswordPage } from '../pages/ResetPassword';
import { useCurrentUserQuery } from '../redux/api/auth/authApiSlice';

function ProjectRoutes() {
    // Run an initial session sweep using the HttpOnly validation endpoint
    const { data: session, isLoading } = useCurrentUserQuery();
    const isAuthenticated = !!session?.user;

    // Prevent rendering wrong redirect states while waiting on backend handshake
    if (isLoading) {
        return null;
    }

    return (
        <BrowserRouter>
            <Routes>
                {/* 1. Public Auth Pages: Redirect logged-in users away from forms */}
                <Route
                    path="/login"
                    element={isAuthenticated ? <Navigate to="/logs" replace /> : <LoginPage />}
                />
                <Route
                    path="/reset-password"
                    element={isAuthenticated ? <Navigate to="/logs" replace /> : <ResetPasswordPage />}
                />

                {/* 2. Protected Layout Group */}
                <Route element={<PrivateRoutes />}>
                    <Route path="/logs" element={<Log />} />
                    <Route path="/dashboard" element={<div>Dashboard</div>} />
                </Route>

                {/* 3. Base Routing Entry Rules */}
                <Route
                    path="/"
                    element={<Navigate to={isAuthenticated ? "/logs" : "/login"} replace />}
                />

                {/* 4. Catch-all 404 Fallback */}
                <Route path="*" element={<NoPage />} />
            </Routes>
        </BrowserRouter>
    );
}

export default ProjectRoutes;
