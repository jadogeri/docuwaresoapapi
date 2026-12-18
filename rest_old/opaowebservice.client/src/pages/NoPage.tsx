import { useNavigate } from "react-router-dom";

function NoPage() {
    const navigate = useNavigate();

    const containerStyle: React.CSSProperties = {
        display: 'flex',
        flexDirection: 'column',
        alignItems: 'center',
        justifyContent: 'center',
        height: '100vh',
        textAlign: 'center',
        fontFamily: 'Arial, sans-serif'
    };

    const buttonStyle: React.CSSProperties = {
        marginTop: '20px',
        padding: '10px 20px',
        fontSize: '1rem',
        cursor: 'pointer',
        backgroundColor: '#007bff',
        color: 'white',
        border: 'none',
        borderRadius: '5px'
    };

    return (
        <div style={containerStyle}>
            <h1 style={{ fontSize: '6rem', margin: 0 }}>404</h1>
            <br /> <br /> <br />

            <h2>Oops! Page Not Found</h2>
            <p>The page you are looking for might have been removed or is temporarily unavailable.</p>
            <button
                style={buttonStyle}
                onClick={() => navigate('/')}
            >
                Go Back Home
            </button>
        </div>
    );
};


export default NoPage;