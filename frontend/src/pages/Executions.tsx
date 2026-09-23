import { useEffect, useState } from "react";
import { Link } from "react-router-dom";

type ExecutionStatus = "Pending" | "Running" | "Completed" | "Failed";

type Execution = {
  id: string;
  workflowId: string;
  workflowName: string;
  status: ExecutionStatus;
  startedAt: string;
  completedAt: string | null;
  errorMessage: string | null;
};

function Executions() {
  const [executions, setExecutions] = useState<Execution[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    fetch("http://localhost:5297/executions")
      .then((response) => {
        if (!response.ok) {
          throw new Error("Falied to load executions.");
        }
        return response.json();
      })
      .then((data) => {
        setExecutions(data);
        setLoading(false);
      })
      .catch(() => {
        setError("Unable to load executions.");
        setLoading(false);
      });
  }, []);

  if (loading) {
    return <p>Loading executions...</p>;
  }

  if (error) {
    return <p>{error}</p>
  }

  return (
    <div>
      <h1>Executions</h1>

      {executions.length === 0 ? (
        <p>No executions found.</p>
      ) : (
        <div>
          {executions.map((execution) => (
            <div key={execution.id}>
              <h2>{execution.workflowName}</h2>
              <p><strong>Status:</strong> {execution.status}</p>
              <p><strong>Started:</strong>{" "}
                {new Date(execution.startedAt).toLocaleString()}
              </p>
              {execution.completedAt && (
                <p>
                  <strong>Completed:</strong>{" "}
                  {new Date(execution.completedAt).toLocaleString()}
                </p>
              )}
              <Link to={`/executions/${execution.id}`}>
                View Details
              </Link>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export default Executions;