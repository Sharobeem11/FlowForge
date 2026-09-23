import { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';

type ExecutionStatus = "Pending" | "Running" | "Completed" | "Failed";

type Execution = {
    id: string;
    workflowId: string;
    status: ExecutionStatus;
    startedAt: string;
    completedAt: string | null;
    errorMessage: string | null;
};

function ExecutionDetails() {
    const { id } = useParams();
    const [execution, setExecution] = useState<Execution | null>(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        if (!id) return;

        const fetchExecution = async () => {
            try {
                const response = await fetch(`http://localhost:5297/executions/${id}`);
                if (!response.ok) {
                    throw new Error("Failed to load execution.");
                }
                const data = await response.json();
                setExecution(data);
                setLoading(false);

                return data;
            } catch {
                setError("Unable to load execution.");
                setLoading(false);
            }
        };
        
        fetchExecution();

        const interval = setInterval(async () => {
            const data = await fetchExecution();
            if (data?.status === "Completed" || data?.status === "Failed") {
                clearInterval(interval);
            }
        }, 2000);

        return () => clearInterval(interval);
    }, [id]);

    if (loading) {
        return <p>Loading execution...</p>;
    }

    if (error) {
        return <p>Error: {error}</p>;
    }

    if (!execution) {
        return <p>Execution not found.</p>;
    }

    return (
        <div>
            <h1>Execution Details</h1>
            <p><strong>Status:</strong> {execution.status}</p>
            <p><strong>Execution ID:</strong> {execution.id}</p>
            <p><strong>Workflow ID:</strong> {execution.workflowId}</p>
            
            <p><strong>Started:</strong>{" "}{new Date(execution.startedAt).toLocaleString()}</p>
            {execution.completedAt && (
                <p><strong>Completed:</strong>{" "}{new Date(execution.completedAt).toLocaleString()}</p>
            )}
            {execution.errorMessage && (
                <p><strong>Error:</strong> {execution.errorMessage}</p>
            )}
        </div>
    );
}

export default ExecutionDetails;