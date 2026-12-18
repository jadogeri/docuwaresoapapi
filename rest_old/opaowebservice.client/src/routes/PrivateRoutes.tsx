import { Navigate, Outlet } from "react-router-dom";
import { useCurrentUserQuery } from '../redux/api/auth/authApiSlice';


function PrivateRoutes() {
    // Automatically forwards the HttpOnly cookie to your ASP.NET Core backend
    const { data: session, isLoading, isError } = useCurrentUserQuery();

    // Show a professional loading spinner while verifying the cookie status
    if (isLoading) {
        return (
            <div className="min-h-screen flex items-center justify-center bg-gray-50">
                <div className="animate-spin rounded-full h-12 w-12 border-t-2 border-b-2 border-blue-600"></div>
            </div>
        );
    }

    // If backend reports an invalid cookie session or network failure, boot to login
    if (isError || !session?.user) {
        return <Navigate to="/login" replace />;
    }

    // Access authorized, allow rendering of nested application layout pages
    return <Outlet />;
}

export default PrivateRoutes;
