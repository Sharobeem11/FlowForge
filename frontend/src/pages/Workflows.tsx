import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';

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
    const [selectedWorkflow, setSelectedWorkflow] = useState<Workflow | null>(null);
    const [input, setInput] = useState("");
    const [executing, setExecuting] = useState(false);
    const navigate = useNavigate();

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

    const executeWorkflow = async () => {
        if (!selectedWorkflow || !input.trim()) return;
        
        setExecuting(true);
        setError("");

        try {
            const response = await fetch(`http://localhost:5297/workflows/${selectedWorkflow.id}/execute`, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({ input: input }),
            });

            if (!response.ok) {
                throw new Error("Failed to execute workflow.");
            }

            const execution = await response.json();
            
            setSelectedWorkflow(null);
            setInput("");
            navigate(`/executions/${execution.id}`);
            
        } catch {
            setError("Unable to execute workflow.");
        } finally {
            setExecuting(false);
        }
    };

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
                            <button 
                                onClick={() => setSelectedWorkflow(workflow)}
                                disabled={workflow.status !== "Active"}
                            >   Execute
                            </button>
                        </div>
                    ))}
                </div>
            )}
            {selectedWorkflow && (
                <div>
                    <h2>Execute {selectedWorkflow.name}</h2>
                    <label>Customer Support Ticket</label>
                    <textarea
                        value={input}
                        onChange={(event) => setInput(event.target.value)}
                        placeholder="Describe the customer's issue..."
                        rows={6}
                    />
                    <div>
                        <button onClick={executeWorkflow} disabled={executing || !input.trim()}>
                            {executing ? "Running..." : "Run Workflow"}
                        </button>
                        <button 
                            onClick={() => {
                                setSelectedWorkflow(null); 
                                setInput("");
                            }} 
                            disabled={executing}
                        >
                            Cancel
                        </button>
                    </div>
                </div>
            )}
        </div>
    );
}

export default Workflows;