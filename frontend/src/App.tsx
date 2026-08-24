import './App.css'

function App() {
  return (
    <main className="page">
      <h1>Identity Platform</h1>
      <p>
        Infrastructure scaffold. Authentication, users, and account features are
        not implemented yet.
      </p>
      <ul>
        <li>API and worker hosts compile and expose liveness at <code>/health</code></li>
        <li>Local Compose provides PostgreSQL, Redis, RabbitMQ, Seq, Prometheus, and Grafana</li>
        <li>See <code>docs/operations/local-development.md</code></li>
      </ul>
    </main>
  )
}

export default App
