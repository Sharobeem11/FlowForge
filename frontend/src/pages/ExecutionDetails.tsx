import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';

type ExecutionStatus = "Pending" | "Running" | "Completed" | "Failed";

type Execution = {
    id: string;
    workflowId: string;
    status: ExecutionStatus;
    startedAt: string;
    completedAt: string | null;
    errorMessage: string | null;
};

type JobResult = {
    id: string;
    jobId: string;
    output: string;
    createdAt: string;
};

type Classification = {
    category: string;
    priority: string;
    summary: string;
    recommendedAction: string;
};

function ExecutionDetails() {
    const { id } = useParams();
    const navigate = useNavigate();
    const [execution, setExecution] = useState<Execution | null>(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [result, setResult] = useState<Classification | null>(null);
    const [retrying, setRetrying] = useState(false);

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

                if (data.status === "Completed") {
                    const resultResponse = await fetch(`http://localhost:5297/executions/${id}/result`);
                    if (resultResponse.ok) {
                        const jobResult: JobResult = await resultResponse.json();
                        const classification: Classification = JSON.parse(jobResult.output);
                        setResult(classification);
                    }
                }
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

    const retryExecution = async () => {
        if (!id) return;
            
        setRetrying(true);
        setError("");

        try {
            const response = await fetch(`http://localhost:5297/executions/${id}/retry`,
                { method: "POST", }
            );

            if (!response.ok) {
                throw new Error("Failed to retry execution.");
            } 

            const newExecution = await response.json();

            navigate(`/executions/${newExecution.id}`);
        } catch {
            setError("Unable to retry execution.");
        } finally {
            setRetrying(false);
        }  
    };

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
            {execution.status === "Failed" && (
                <button onClick={retryExecution} disabled={retrying}>
                    {retrying ? "Retrying..." : "Retry Execution"}
                </button>
            )}
            <p><strong>Execution ID:</strong> {execution.id}</p>
            <p><strong>Workflow ID:</strong> {execution.workflowId}</p>
            
            <p><strong>Started:</strong>{" "}{new Date(execution.startedAt).toLocaleString()}</p>
            {execution.completedAt && (
                <p><strong>Completed:</strong>{" "}{new Date(execution.completedAt).toLocaleString()}</p>
            )}
            {execution.errorMessage && (
                <p><strong>Error:</strong> {execution.errorMessage}</p>
            )}

            {result && (
                <div>
                    <h2>AI Classification</h2>
                    <p><strong>Category:</strong> {result.category}</p>
                    <p><strong>Priority:</strong> {result.priority}</p>
                    <p><strong>Summary:</strong> {result.summary}</p>
                    <p><strong>Recommended Action:</strong>{" "}{result.recommendedAction}</p>
                </div>
            )}
        </div>
    );
}

export default ExecutionDetails;