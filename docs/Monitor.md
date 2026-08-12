# 🔄 Диаграмма работы `Monitor` в C#

```mermaid
flowchart TD
    subgraph Monitor["🧩 Объект с Monitor"]
        Owner["🔹 Владелец монитора (поток A)"]
        EQ["📥 Entry Queue (ждущие войти потоки)"]
        WQ["⏸ Wait Queue (потоки, вызвавшие Wait)"]
    end

    A1["Thread A\n(владеет монитором)"] -->|"Monitor.Wait()"| WQ
    B1["Thread B\n(ждёт входа)"] -->|"Monitor.Enter"| EQ
    C1["Thread C\n(ждёт входа)"] -->|"Monitor.Enter"| EQ

    WQ -->|"Monitor.Pulse()"| EQ
    EQ -->|"Monitor.Enter успешен"| Owner
    Owner -->|"Monitor.Exit()"| EQ

    style Monitor fill:#2f3542,stroke:#57606f,stroke-width:2px,color:#fff
    style EQ fill:#ffa502,stroke:#eccc68
    style WQ fill:#70a1ff,stroke:#1e90ff
    style Owner fill:#2ed573,stroke:#7bed9f