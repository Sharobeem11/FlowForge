import { useEffect, useState } from "react";

type ExecutionStatus = "Pending" | "Running" | "Completed" | "Failed";

type Execution = {
  id: string;
  workflowId: string;
  status: ExecutionStatus;
  startedAt: string;
  completedAt: string | null;
  errorMessage: string | null;
};

function Executions() {
  const [executions, setExecutions] = useState<Execution[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    fetch("http://localhost:5297/executions")
      .then((response) => response.json())
      .then((data) => {
        setExecutions(data);
        setLoading(false);
      });
  }, []);

  if (loading) {
    return <p>Loading executions...</p>;
  }

  return (
    <div>
      <h1>Executions</h1>

      {executions.length === 0 ? (
        <p>No executions found.</p>
      ) : (
        <ul>
          {executions.map((execution) => (
            <li key={execution.id}>
              <strong>{execution.status}</strong>
              {" — "}
              {execution.id}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export default Executions;