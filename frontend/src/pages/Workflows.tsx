import { useEffect, useState } from 'react';

type WorkflowStatus = "Active" | "Inactive";

type Workflow = {
    id: string;
    name: string;
    description: string;
    status: WorkflowStatus;
    createdAt: string;
};

function Workflows() {
    const [workflows, setWorkflows] = useState<Workflow[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        fetch("http://localhost:5297/workflows")
            .then(response => {
                if (!response.ok) {
                    throw new Error("Failed to load workflows.");
                }
                return response.json();
            })
            .then(data => {
                setWorkflows(data);
                setLoading(false);
            })
            .catch(() => {
                setError("Unable to load workflows.");
                setLoading(false);
            });
    }, []);

    if (loading) {
        return <p>Loading workflows...</p>;
    }

    if (error) {
        return <p>Error: {error}</p>;
    }

    return (
        <div>
            <h1>Workflows</h1>

            {workflows.length === 0 ? (
                <p>No workflows found.</p>
            ) : (
                <div>
                    {workflows.map((workflow) => (
                        <div key={workflow.id}>
                            <h2>{workflow.name}</h2>
                            <p>{workflow.description}</p>
                            <p>Status: <strong>{workflow.status}</strong></p>
                        </div>
                    ))}
                </div>
            )}
        </div>
    );
}

export default Workflows;