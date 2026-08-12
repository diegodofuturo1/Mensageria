# Plano de Implementação — Mensageria "na mão"

## Objetivo

Projeto de estudo para entender **conceitos de mensageria** (fila, publish/subscribe,
at-least-once delivery, idempotência, retry/backoff, dead-letter, competing consumers)
implementando tudo **na mão**, sem RabbitMQ, Kafka, Azure Service Bus, MassTransit,
NServiceBus ou qualquer outro broker/framework de mensageria pronto.

A única infraestrutura de persistência é o **SQL Server**, e a fila é modelada como
tabela(s) nesse banco, consumida por processos separados via polling com lock de linha.

Stack: **.NET (ASP.NET Core + EF Core)**, **Blazor Server**, **SQL Server**, **Docker / docker-compose**.

## Domínio de exemplo

- **Serie** (1) → (N) **Temporada** (1) → (N) **Episodio**
- Um **Episodio** pode receber uma **Avaliacao** (nota).
- A nota da **Temporada** = média das notas dos seus Episodios avaliados.
- A nota da **Serie** = média das notas das suas Temporadas avaliadas.

O recálculo de média **não é feito de forma síncrona no mesmo request** — é aí que entra
a mensageria: avaliar um episódio dispara um evento assíncrono que recalcula a
temporada, que por sua vez dispara outro evento que recalcula a série. Isso existe
propositalmente para ter uma cadeia de eventos encadeados para observar na prática.

## Decisões já tomadas

- **Blazor Server** (não WASM) — simplifica hospedagem em Docker e permite usar SignalR
  nativo para refletir na UI quando o processamento assíncrono terminar.
- **Fila via tabela no SQL Server** (poor man's queue), consumida com
  `SELECT ... WITH (UPDLOCK, READPAST, ROWLOCK)` para lock seguro entre concorrentes.
- **Múltiplos consumidores concorrentes** (competing consumers) rodando como réplicas
  do mesmo worker no docker-compose, para observar lock de linha e distribuição de carga.
- **`Mensageria.Mensageria` é uma lib genérica** (sem dependência do domínio Series):
  implementa Outbox/Fila/Publisher/Consumer usando apenas SQL Server bruto, para poder
  ser reaproveitada em qualquer domínio. `Mensageria.Infra` referencia `Dominio` +
  `Mensageria` e é quem integra as duas coisas (grava o Outbox na mesma transação do
  `SaveChanges`).
- **`Mensageria.Blazor` fala com `Mensageria.Api` via HTTP** (não referencia
  `Infra`/`Mensageria` diretamente) — mantém o Blazor como camada de apresentação pura
  e a Api como único ponto de escrita/leitura no banco, mesmo o Blazor rodando no
  servidor. `Blazor` referencia só `Dominio` para reaproveitar os tipos/DTOs.

## Arquitetura / Projetos da solução

```
Mensageria.sln
 ├─ src/
 │   ├─ Mensageria.Dominio/         Entidades e regras de domínio (Serie, Temporada, Episodio, Avaliacao)
 │   ├─ Mensageria.Infra/           DbContext (EF Core), Migrations, Repositórios
 │   ├─ Mensageria.Mensageria/      O "broker na mão": Outbox, Fila, Publisher, Dispatcher, Consumer base
 │   ├─ Mensageria.Api/             ASP.NET Core Web API (CRUD + endpoint de avaliação)
 │   ├─ Mensageria.Blazor/          Blazor Server (UI)
 │   └─ Mensageria.Worker/          Processo consumidor (background service), replicável
 ├─ docker-compose.yml
 └─ PLANO.md
```

Fluxo de alto nível:

```mermaid
sequenceDiagram
    participant UI as Blazor
    participant Api as Mensageria.Api
    participant DB as SQL Server (Outbox/Fila)
    participant W1 as Worker (réplica 1)
    participant W2 as Worker (réplica 2)

    UI->>Api: POST /episodios/{id}/avaliar
    Api->>DB: Grava Avaliacao + insere OutboxMessage (mesma transação)
    Note over Api,DB: Transactional Outbox garante atomicidade

    loop Polling
        W1->>DB: SELECT TOP N ... WITH (UPDLOCK, READPAST)
        W2->>DB: SELECT TOP N ... WITH (UPDLOCK, READPAST)
    end
    DB-->>W1: Reserva mensagem "EpisodioAvaliado"
    W1->>DB: Recalcula média da Temporada
    W1->>DB: Insere novo OutboxMessage "TemporadaRecalculada"
    W1->>DB: Marca mensagem original como Processada

    DB-->>W2: Reserva mensagem "TemporadaRecalculada"
    W2->>DB: Recalcula média da Serie
    W2->>DB: Marca mensagem como Processada
    W2->>UI: (opcional) Notifica via SignalR
```

## Modelo de dados

### Domínio

- `Series (Id, Titulo, NotaMedia)`
- `Temporadas (Id, SerieId, Numero, NotaMedia)`
- `Episodios (Id, TemporadaId, Numero, Titulo)`
- `Avaliacoes (Id, EpisodioId, Nota, CriadoEm)`

### Mensageria (o "broker na mão")

**OutboxMessages** (escrita transacional junto com o domínio, no mesmo `DbContext.SaveChanges`):

| Coluna      | Tipo             | Observação                                      |
| ----------- | ---------------- | ----------------------------------------------- |
| Id          | uniqueidentifier | PK                                              |
| Tipo        | nvarchar         | ex.: `EpisodioAvaliado`, `TemporadaRecalculada` |
| Payload     | nvarchar(max)    | JSON serializado                                |
| CriadoEm    | datetime2        |                                                 |
| PublicadoEm | datetime2 null   | quando foi movido para a Fila                   |

**FilaMensagens** (a fila real, consumida pelos Workers):

| Coluna       | Tipo             | Observação                                                        |
| ------------ | ---------------- | ----------------------------------------------------------------- |
| Id           | uniqueidentifier | PK                                                                |
| Tipo         | nvarchar         |                                                                   |
| Payload      | nvarchar(max)    |                                                                   |
| Status       | tinyint          | `Pendente`, `EmProcessamento`, `Processada`, `Falhou`, `MortaDLQ` |
| Tentativas   | int              | contador para retry/backoff                                       |
| DisponivelEm | datetime2        | "visibility timeout" — quando volta a poder ser pega              |
| LockadoPor   | nvarchar null    | identificador da instância do worker que reservou                 |
| LockadoEm    | datetime2 null   |                                                                   |
| CriadoEm     | datetime2        |                                                                   |
| ProcessadoEm | datetime2 null   |                                                                   |

**MensagensProcessadas** (Inbox — garante idempotência caso a mesma mensagem seja
entregue mais de uma vez):

| Coluna       | Tipo             | Observação                       |
| ------------ | ---------------- | -------------------------------- |
| MensagemId   | uniqueidentifier | PK, FK lógica para FilaMensagens |
| ProcessadoEm | datetime2        |                                  |

## Design do broker "na mão" (Mensageria.Mensageria)

1. **Publisher** — dentro da mesma transação EF Core que grava a mudança de domínio,
   insere uma linha em `OutboxMessages`. Isso é o **padrão Outbox Transacional**: nunca
   se perde um evento e nunca se grava um evento "fantasma" sem a mudança de domínio
   correspondente (e vice-versa).
2. **Dispatcher** (hosted service dentro da Api, ou um worker dedicado) — lê
   `OutboxMessages` não publicadas periodicamente e insere a mensagem correspondente em
   `FilaMensagens`, marcando `PublicadoEm`. Esse passo existe para simular a
   "publicação" separada da "escrita local", como acontece com brokers reais.
3. **Consumer base** (usada pelo Worker) — em loop:
   - Reserva um lote com
     `SELECT TOP (@n) ... WITH (UPDLOCK, READPAST, ROWLOCK) WHERE Status = Pendente AND DisponivelEm <= SYSUTCDATETIME()`,
     atualiza `Status = EmProcessamento`, `LockadoPor`, `LockadoEm` na mesma transação
     (isso é o que permite múltiplas réplicas concorrentes sem duplicar trabalho).
   - Verifica em `MensagensProcessadas` se o `MensagemId` já foi tratado (idempotência,
     proteção contra at-least-once delivery).
   - Executa o handler correspondente ao `Tipo` (dispatch por tipo, tipo um
     `Dictionary<string, IHandler>`).
   - E `MensagensProcessadas`.
   - Em caso de falha: incrementa `Tentativas`, calcula backoff exponencial e atualiza
     `DisponivelEm = agora + backoff`; se `Tentativas > limite`, marca `MortaDLQ`.
   - **Recuperação de crash**: se um worker morre com mensagens `EmProcessamento`, um
     job de "reaper" (ou o próprio SELECT de reserva) libera mensagens cujo
     `LockadoEm` passou de um timeout de visibilidade, voltando-as para `Pendente`.

## Fases de implementação

- [x] **Fase 1 — Ambiente (Chocolatey + PowerShell)** ✅ concluída
  - Script real em `scripts/setup-ambiente.ps1`.
  - Estado validado nesta máquina: Chocolatey, .NET SDK, Git e `dotnet-ef` já
    presentes; Docker Desktop precisou ser reparado (`choco uninstall` +
    `install --force`, pois o registro do Choco estava inconsistente com o disco) e
    depois iniciado manualmente. Engine validado com `docker info` e smoke test
    `docker run --rm hello-world` executado com sucesso.
  - Script PowerShell (`scripts/setup-ambiente.ps1`) que:
    1. Verifica se o **Chocolatey** está instalado; se não, instala (via `Set-ExecutionPolicy`
       - `iex` do script oficial `install.ps1` do choco).
    2. Instala via `choco install -y` tudo o que for necessário: `docker-desktop`,
       `dotnet-sdk`, `git` (se ausente) e, opcionalmente, `azure-data-studio` para
       inspecionar o SQL Server.
    3. Instala a ferramenta `dotnet-ef` global (`dotnet tool install --global dotnet-ef`).
    4. Inicia o **Docker Desktop** (`Start-Process`) e aguarda em loop o engine responder
       (`docker info`) antes de seguir — isso sobe a "instância do Docker" localmente.
    5. Sobe a instância do SQL Server via `docker compose up -d sqlserver` como smoke
       test do ambiente, e valida a conexão (`docker exec ... sqlcmd -Q "SELECT 1"`).
  - Script pensado para ser **idempotente**: pode ser rodado várias vezes sem quebrar
    (cada passo checa se já está satisfeito antes de agir).
  - Esboço do script:

    ```powershell
    # scripts/setup-ambiente.ps1

    # 1. Chocolatey
    if (-not (Get-Command choco -ErrorAction SilentlyContinue)) {
        Set-ExecutionPolicy Bypass -Scope Process -Force
        [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor 3072
        Invoke-Expression ((New-Object System.Net.WebClient).DownloadString('https://community.chocolatey.org/install.ps1'))
    }

    # 2. Pacotes necessários
    $pacotes = @('docker-desktop', 'dotnet-sdk', 'git')
    foreach ($pacote in $pacotes) {
        choco install $pacote -y --no-progress
    }

    # 3. Ferramenta dotnet-ef
    dotnet tool install --global dotnet-ef 2>$null

    # 4. Subir o Docker Desktop e aguardar o engine
    Start-Process "C:\Program Files\Docker\Docker\Docker Desktop.exe" -ErrorAction SilentlyContinue
    Write-Host "Aguardando o Docker Engine responder..."
    do {
        Start-Sleep -Seconds 3
        docker info *> $null
    } until ($LASTEXITCODE -eq 0)

    # 5. Smoke test: subir o SQL Server e validar
    docker compose up -d sqlserver
    docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P $env:MSSQL_SA_PASSWORD -Q "SELECT 1"
    ```

  - Critério de pronto: `docker ps` mostra o container do SQL Server saudável e o
    `sqlcmd` retorna `1` sem erro, tudo disparado por um único comando PowerShell.

- [x] **Fase 2 — Esqueleto** ✅ concluída
  - Solution `Mensageria.sln` + 6 projetos criados em `src/` (todos net10.0):
    `Mensageria.Dominio`, `Mensageria.Mensageria`, `Mensageria.Infra` (classlib),
    `Mensageria.Api` (webapi), `Mensageria.Blazor` (blazor, interatividade Server),
    `Mensageria.Worker` (worker service). Referências entre projetos conforme a
    seção "Decisões já tomadas". Build da solution passa com 0 erros/0 avisos
    (corrigido um NU1903 do `Microsoft.OpenApi` 2.0.0, pinado para 2.11.0).
  - `docker-compose.yml` criado só com o serviço `sqlserver` (imagem
    `mcr.microsoft.com/mssql/server:2022-latest`, healthcheck via `sqlcmd`, volume
    nomeado, senha via `.env`/`MSSQL_SA_PASSWORD`).
  - Conexão validada: `docker compose up -d sqlserver` → container `healthy` →
    `sqlcmd -Q "SELECT @@VERSION"` respondeu com sucesso (SQL Server 2022 no Linux).
  - Nota de troubleshooting: logo após reinstalar o Docker Desktop, o pull de imagens
    do `mcr.microsoft.com` estava anormalmente lento (~0,3MB/s, imagens do Docker Hub
    normais); um **restart do Docker Desktop** resolveu — ficou registrado caso se
    repita.

- [x] **Fase 3 — Domínio e persistência** ✅ concluída
  - Entidades criadas em `Mensageria.Dominio` (`Serie`, `Temporada`, `Episodio`,
    `Avaliacao`), com construtores que geram o `Id` e `NotaMedia`/`Nota` protegidos por
    setters privados (recalculo só acontece via `AtualizarNotaMedia`, que será chamado
    pelos handlers de mensageria na Fase 8).
  - `MensageriaDbContext` + `IEntityTypeConfiguration<T>` por entidade em
    `Mensageria.Infra/Configuracoes` (chaves, tamanhos, `decimal(4,2)` para notas,
    índices únicos `SerieId+Numero` e `TemporadaId+Numero`, 1:1 `Episodio`↔`Avaliacao`,
    check constraint `Nota BETWEEN 1 AND 10`).
  - Seed de exemplo (`SeedData.cs`, aplicado via `HasData` na migration): 1 série, 2
    temporadas, 5 episódios e 5 avaliações, com as médias já pré-calculadas à mão
    (8.00 em ambas as temporadas e na série) — a partir da Fase 5 essas médias passam
    a ser recalculadas pelos workers via mensageria.
  - Pacotes: `Microsoft.EntityFrameworkCore.SqlServer`/`Design` 10.0.10 no `Infra`;
    ferramenta global `dotnet-ef` atualizada de 8.0.6 para 10.0.10.
  - `IDesignTimeDbContextFactory` lê a connection string da variável de ambiente
    `MENSAGERIA_DB_CONNECTION` (não fica hardcoded no código). Para rodar comandos do
    `dotnet-ef` localmente:
    ```bash
    source .env
    export MENSAGERIA_DB_CONNECTION="Server=localhost,1433;Database=Mensageria;User Id=sa;Password=$MSSQL_SA_PASSWORD;TrustServerCertificate=True;"
    dotnet ef database update --project src/Mensageria.Infra --startup-project src/Mensageria.Infra
    ```
  - Migration `InicialSerieTemporadaEpisodio` aplicada no SQL Server do docker-compose
    e validada com uma query manual via `sqlcmd` — tabelas, relacionamentos e seed
    conferem.

- [ ] **Fase 4 — API e Blazor sem mensageria (baseline síncrono)**
  - CRUD básico + endpoint de avaliação que recalcula a média **na hora**, sem fila.
  - Objetivo: ter algo funcionando ponta a ponta antes de complicar com mensageria.

- [ ] **Fase 5 — Outbox transacional**
  - Trocar o recálculo síncrono: avaliar episódio só grava a `Avaliacao` +
    `OutboxMessage("EpisodioAvaliado")` na mesma transação. Nenhum recálculo ainda.

- [ ] **Fase 6 — Dispatcher (Outbox → Fila)**
  - Hosted service que move `OutboxMessages` pendentes para `FilaMensagens`.

- [ ] **Fase 7 — Worker consumidor single-instance**
  - Implementa o loop de polling com lock, processa `EpisodioAvaliado` recalculando a
    média da Temporada e publicando `TemporadaRecalculada`.

- [ ] **Fase 8 — Encadeamento até a Serie**
  - Handler de `TemporadaRecalculada` recalcula a média da Serie.
  - Nesse ponto a cadeia completa Episódio → Temporada → Série via mensageria está de
    pé.

- [ ] **Fase 9 — Idempotência, retry, backoff, DLQ**
  - Tabela `MensagensProcessadas`, backoff exponencial, limite de tentativas, status
    `MortaDLQ`, tela simples (ou log) para inspecionar mensagens mortas.

- [ ] **Fase 10 — Competing consumers**
  - Subir 2+ réplicas do `Mensageria.Worker` no docker-compose
    (`docker compose up --scale worker=3`), validar via logs que cada mensagem é
    processada exatamente uma vez apesar de várias réplicas competindo pelo lock.

- [ ] **Fase 11 — Feedback em tempo real na UI**
  - SignalR Hub na Api/Blazor: quando a Serie/Temporada é recalculada, notifica a UI
    para atualizar sem F5.

- [ ] **Fase 12 — Observabilidade e experimentos**
  - Logs estruturados por mensagem (id, tipo, tentativa, worker que processou).
  - Painel simples (Blazor) mostrando: mensagens pendentes, em processamento,
    processadas, na DLQ.
  - Experimentos sugeridos (ver seção abaixo).

## Esboço do docker-compose

```yaml
services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: "<definir>"
    ports:
      - "1433:1433"

  api:
    build: ./src/Mensageria.Api
    depends_on: [sqlserver]

  blazor:
    build: ./src/Mensageria.Blazor
    depends_on: [api]
    ports:
      - "5000:8080"

  worker:
    build: ./src/Mensageria.Worker
    depends_on: [sqlserver]
    deploy:
      replicas: 3 # competing consumers
```

## Experimentos de aprendizado sugeridos (após a Fase 10)

- Matar um worker (`docker kill`) no meio do processamento e observar a mensagem voltar
  a `Pendente` após o timeout de visibilidade.
- Forçar uma exceção no handler para ver o backoff exponencial e, depois de N
  tentativas, a mensagem cair na DLQ.
- Subir 3 réplicas de worker e confirmar, pelos logs, que nenhuma mensagem é
  processada duas vezes (lock funcionando) mas o throughput aumenta.
- Simular entrega duplicada manualmente (reinserir uma linha já processada em
  `FilaMensagens`) e confirmar que a tabela `MensagensProcessadas` bloqueia o
  reprocessamento (idempotência).
- Comparar o comportamento com um polling agressivo (100ms) vs. espaçado (5s) e discutir
  trade-off latência vs. carga no banco — o mesmo dilema existe em brokers reais
  (long-polling, prefetch, etc.).

## Fora de escopo (propositalmente)

- Qualquer broker de mensageria gerenciado (RabbitMQ, Kafka, Azure Service Bus, SQS,
  MassTransit, NServiceBus, Wolverine, etc.) — o objetivo é entender os mecanismos por
  baixo dos panos.
- Autenticação/autorização robusta, multi-tenant, deploy em nuvem — o foco é
  mensageria, não esses outros assuntos.
