# E-Commerce Microservices

Sistema de e-commerce construído com arquitetura de microsserviços, comunicação assíncrona via RabbitMQ e containerização com Docker.

> O foco deste projeto é demonstrar **comunicação assíncrona entre serviços**, padrões de mensageria e resiliência em sistemas distribuídos.

---

## Arquitetura

```
POST /orders
     │
     ▼
┌─────────────┐
│   Orders    │  ──── publica "OrderCreated" ────►  RabbitMQ (fanout exchange)
│   Service   │                                          │
└─────────────┘                          ┌──────────────┴──────────────┐
                                         ▼                             ▼
                               ┌──────────────────┐       ┌────────────────────┐
                               │    Inventory     │       │   Notifications    │
                               │    Service       │       │   Service          │
                               │                  │       │                    │
                               │ baixa o estoque  │       │ envia notificação  │
                               └──────────────────┘       └────────────────────┘
                                         │                             │
                                    falha?                        falha?
                                         │                             │
                                         ▼                             ▼
                               inventory.dlq                notifications.dlq
```

### Serviços

**Orders** — API REST que recebe pedidos e publica eventos no RabbitMQ. Não sabe quem vai processar — apenas publica e segue.

**Inventory** — Worker que consome eventos `OrderCreated` e atualiza o estoque. Roda de forma totalmente independente do Orders.

**Notifications** — Worker que consome os mesmos eventos e registra notificações. Também independente.

**Contracts** — Biblioteca compartilhada com os contratos das mensagens. Garante que todos os serviços falem a mesma língua.

---

## Por que mensageria assíncrona?

Em uma arquitetura síncrona (HTTP entre serviços), se o Inventory estiver fora do ar no momento do pedido, o pedido falha. Com mensageria:

- O Orders publica a mensagem e retorna 201 imediatamente
- Se o Inventory estiver fora do ar, a mensagem fica na fila esperando
- Quando o Inventory volta, ele processa todas as mensagens pendentes
- Nenhum dado é perdido

---

## Conceitos de RabbitMQ utilizados

**Exchange Fanout** — recebe a mensagem do Orders e a copia para todas as filas conectadas. Inventory e Notifications recebem a mesma mensagem simultaneamente sem que o Orders precise conhecê-los.

**Durable queues** — filas marcadas como `durable: true` sobrevivem a um restart do RabbitMQ. Mensagens não são perdidas se o broker reiniciar.

**Manual Ack** — consumers só confirmam (`BasicAck`) após processar com sucesso. Se o serviço cair antes de confirmar, o RabbitMQ recoloca a mensagem na fila.

**Dead Letter Queue (DLQ)** — mensagens que falham no processamento são enviadas para uma fila separada (`inventory.dlq`, `notifications.dlq`) em vez de serem descartadas ou recolocadas em loop infinito. Permite inspecionar e reprocessar falhas.

---

## Resiliência

**Retry na conexão** — os consumers tentam reconectar ao RabbitMQ automaticamente com intervalo de 5 segundos. Resolve a race condition de startup onde os serviços sobem antes do RabbitMQ estar pronto.

**Dead Letter Queue** — falhas de processamento não resultam em perda de mensagem. A mensagem vai para a DLQ onde pode ser inspecionada via RabbitMQ Management UI.

---

## Tecnologias

- **ASP.NET Core 10** — Minimal API para o serviço de Orders
- **RabbitMQ** — Message broker para comunicação assíncrona
- **RabbitMQ.Client** — SDK oficial para .NET
- **BackgroundService** — base class do .NET para workers de longa duração
- **Docker + Docker Compose** — containerização e orquestração local

---

## Como rodar localmente

### Pré-requisitos

- [Docker](https://www.docker.com/products/docker-desktop)

### Subindo todos os serviços

```bash
git clone https://github.com/feliperbatista/ecommerce-microservices.git
cd ecommerce-microservices

docker compose up --build
```

Serviços disponíveis:
- **Orders API**: `http://localhost:8080`
- **RabbitMQ Management UI**: `http://localhost:15672` (login: `guest` / `guest`)

### Testando o fluxo completo

```bash
curl -X POST http://localhost:8080/orders \
  -H "Content-Type: application/json" \
  -d '{
    "productId": "prod-123",
    "quantity": 2,
    "totalPrice": 99.99
  }'
```

Após o POST, verifique os logs:

```bash
docker compose logs inventory notifications
```

Você verá ambos os serviços processando o mesmo evento.

---

## Testando a Dead Letter Queue

Para simular uma falha e ver a DLQ em ação:

1. Abra `src/Inventory/Messaging/InventoryConsumer.cs`
2. No handler `ReceivedAsync`, adicione `throw new Exception("Simulated failure");` no início do `try`
3. Rode `docker compose up --build`
4. Faça um POST em `/orders`
5. Acesse `http://localhost:15672` → Queues → `inventory.dlq`
6. A mensagem estará lá, pronta para ser inspecionada ou reprocessada

---

## Estrutura do projeto

```
src/
├── Contracts/          # Contratos de mensagens compartilhados
├── Orders/             # API REST — publica eventos
├── Inventory/          # Worker — consome e atualiza estoque
└── Notifications/      # Worker — consome e envia notificações
```
