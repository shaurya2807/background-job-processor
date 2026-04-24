# Background Job Processor

Async job processing system built with .NET 8, RabbitMQ, and MongoDB — designed as a production-quality portfolio project demonstrating clean architecture, distributed messaging, and reliable worker patterns.

## Architecture

```
HTTP Client
    │
    ▼
┌───────────────────┐
│  ASP.NET Core     │  POST /api/jobs   ──►  MongoDB (persist)
│  Web API          │                         │
│  (JobsController) │  ──► RabbitMQ ──────────┘
└───────────────────┘       jobs.exchange
                                │
                          jobs.queue
                                │
                    ┌───────────▼───────────┐
                    │   JobWorkerService    │  (BackgroundService)
                    │   BasicQos: 1         │
                    └───────────┬───────────┘
                                │
               ┌────────────────┼────────────────┐
               ▼                ▼                ▼
        EmailJobHandler  ReportJobHandler  DataSyncJobHandler
               │
               ▼
         MongoDB (update status)
               │
         DeadLetterQueue (jobs.dlq) ◄── jobs.dlx (on TTL/reject)
```

## Tech Stack

| Layer          | Technology              | Purpose                      |
|----------------|-------------------------|------------------------------|
| API            | ASP.NET Core 8 Web API  | HTTP endpoints               |
| Messaging      | RabbitMQ 3.x            | Async job dispatch           |
| Persistence    | MongoDB 7.x             | Job storage & status updates |
| Driver (MQ)    | RabbitMQ.Client 7.x     | Channel, consumer, topology  |
| Driver (DB)    | MongoDB.Driver 3.x      | CRUD with compound indexes   |
| Worker         | .NET BackgroundService  | Hosted consumer              |

## How to Run Locally

**Prerequisites:** .NET 8 SDK, MongoDB running on `localhost:27017`, RabbitMQ on `localhost:5672`

```bash
git clone https://github.com/shaurya2807/background-job-processor.git
cd background-job-processor
dotnet run --project src/BackgroundJobProcessor.Api/ --urls "http://localhost:5000"
```

## API Endpoints

| Method | Path                    | Description                          |
|--------|-------------------------|--------------------------------------|
| POST   | `/api/jobs`             | Create & enqueue a job               |
| GET    | `/api/jobs/{id}`        | Get job by ID                        |
| GET    | `/api/jobs?status=X`    | Filter jobs by status                |
| GET    | `/health`               | Health check                         |

**Job statuses:** `Pending`, `Running`, `Completed`, `Failed`, `DeadLettered`

**Supported job types:** `email`, `report`, `data_sync`

### Create a job

```bash
curl -X POST http://localhost:5000/api/jobs \
  -H "Content-Type: application/json" \
  -d '{
    "jobType": "email",
    "payload": { "to": "ops@grab.com", "subject": "Alert", "body": "..." },
    "priority": 1,
    "maxAttempts": 3
  }'
```

## RabbitMQ Topology

```
jobs.exchange (direct)
    └── routing key "job" ──► jobs.queue (durable, TTL=5min)
                                    │
                              x-dead-letter-exchange
                                    │
                              jobs.dlx (fanout)
                                    └──► jobs.dlq (dead letter queue)
```

- **`jobs.exchange`** — direct exchange; all published jobs arrive here with routing key `"job"`
- **`jobs.queue`** — main consumer queue; messages expire to DLX after 5 minutes
- **`jobs.dlx`** — fanout exchange receiving dead-lettered or TTL-expired messages
- **`jobs.dlq`** — stores messages that exceeded max attempts or timed out for manual inspection

## Retry Behaviour

Each job tracks `Attempts` and `MaxAttempts`. On handler failure:
- If `Attempts < MaxAttempts`: `BasicNack(requeue: true)` — message re-enters the queue
- If `Attempts >= MaxAttempts`: status set to `DeadLettered`, `BasicAck` — message removed
- `BasicQos(prefetchCount: 1)` ensures one in-flight message per worker
