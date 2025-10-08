# Mirror Networking Setup Guide

## Wat is Mirror Networking?

Mirror is een open-source, high-level networking library voor Unity. Het is een fork van Unity's originele UNET systeem maar dan stabieler, sneller en beter onderhouden. Mirror is perfect voor MMORPGs omdat het:

- **Eenvoudige API**: Makkelijk te implementeren networking
- **Hoge Performance**: Optimized voor veel spelers
- **Reliable**: Actief onderhouden door de community
- **Cross-Platform**: Werkt op alle Unity platforms

## Installatie

### Optie 1: Via Package Manager (Aanbevolen)

1. Open Unity Package Manager (Window > Package Manager)
2. Klik op het "+" symbool en selecteer "Add package from git URL"
3. Voeg toe: `https://github.com/vis2k/Mirror.git`

### Optie 2: Via OpenUPM

Het project is al geconfigureerd met OpenUPM in `Packages/manifest.json`:

```json
{
  "scopedRegistries": [
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": [
        "com.mirror-networking.mirroring"
      ]
    }
  ]
}
```

### Optie 3: Asset Store

Download Mirror van de Unity Asset Store (gratis).

## Project Setup

### 1. NetworkManager Setup

Maak een GameObject in je scene met de volgende components:

```
GameObject: NetworkManager
├── MMORPGNetworkManager (Script)
├── TelepathyTransport (Component)
└── NetworkManagerHUD (Optional - voor testing)
```

### 2. Player Prefab

Maak een Player prefab met:

```
Player Prefab
├── PlayerController (NetworkBehaviour)
├── CharacterController
├── Animator
├── NetworkIdentity (automatisch toegevoegd)
└── NetworkTransform (voor positie sync)
```

**Belangrijk**: De Player prefab moet worden toegewezen aan het `playerPrefab` veld in de NetworkManager!

### 3. Scene Setup

Voor elke scene die networking gebruikt:

1. Voeg de NetworkManager GameObject toe
2. Configureer spawn points
3. Voeg NetworkIdentity toe aan interactable objects

## Mirror Networking Concepten

### NetworkBehaviour

Alle scripts die netwerk functionaliteit nodig hebben moeten van `NetworkBehaviour` erven:

```csharp
public class PlayerController : NetworkBehaviour
{
    // Netwerk code hier
}
```

### SyncVars

Automatisch gesynchroniseerde variabelen:

```csharp
[SyncVar] public int health = 100;
[SyncVar] public string playerName = "Player";
```

### Commands

Client → Server calls:

```csharp
[Command]
void CmdPerformAttack()
{
    // Deze code draait op de server
    Debug.Log("Player attacked!");
}
```

**Gebruik**: `CmdPerformAttack();`

### ClientRpc

Server → Client(s) calls:

```csharp
[ClientRpc]
void RpcShowDamage(int damage)
{
    // Deze code draait op alle clients
    ShowDamageEffect(damage);
}
```

**Gebruik**: `RpcShowDamage(25);`

### Authority

- **hasAuthority**: True voor objecten die deze client controleert
- **isLocalPlayer**: True voor de lokale player
- **isServer**: True als dit de server is
- **isClient**: True als dit een client is

## MMORPG Implementatie

### Network Architecture

```
Client A ←→ Server ←→ Client B
                ↕
            Database
```

### Player Management

```csharp
public override void OnServerAddPlayer(NetworkConnectionToClient conn)
{
    // Spawn player op server
    GameObject player = Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);
    NetworkServer.AddPlayerForConnection(conn, player);
}
```

### Chat System

```csharp
// Client stuurt bericht
[Command]
void CmdSendChatMessage(string message)
{
    // Server valideert en verstuurt naar alle clients
    RpcReceiveChatMessage(connectionToClient.identity.name, message);
}

[ClientRpc]
void RpcReceiveChatMessage(string playerName, string message)
{
    // Toon bericht op alle clients
    ChatUI.AddMessage($"{playerName}: {message}");
}
```

### Combat System

```csharp
[Command]
void CmdAttack(uint targetId)
{
    // Server-authoritative combat
    if (NetworkServer.spawned.TryGetValue(targetId, out NetworkIdentity target))
    {
        var targetPlayer = target.GetComponent<PlayerController>();
        targetPlayer.TakeDamage(attackDamage);
    }
}
```

## Performance Tips

### 1. Netwerk Update Rate

```csharp
// Verminder network updates voor movement
private float lastNetworkUpdate;
private float networkUpdateRate = 20f; // 20 Hz

private void Update()
{
    if (isLocalPlayer && Time.time - lastNetworkUpdate >= 1f / networkUpdateRate)
    {
        CmdUpdatePosition(transform.position);
        lastNetworkUpdate = Time.time;
    }
}
```

### 2. Interest Management

Mirror heeft ingebouwde distance-based culling:

```csharp
// In NetworkManager
public override bool OnCheckObserver(NetworkIdentity identity, NetworkConnectionToClient newObserver)
{
    // Alleen sync spelers binnen bepaalde afstand
    return Vector3.Distance(identity.transform.position, newObserver.identity.transform.position) < maxObserverDistance;
}
```

### 3. Batch Operations

```csharp
// Verstuur meerdere acties in één command
[Command]
void CmdBatchActions(ActionData[] actions)
{
    foreach (var action in actions)
    {
        ProcessAction(action);
    }
}
```

## Debugging

### NetworkManagerHUD

Voeg `NetworkManagerHUD` component toe voor runtime debugging:

- Start Host/Server/Client
- Connection status
- Network statistics

### Console Logging

```csharp
// Network events loggen
public override void OnStartServer()
{
    Debug.Log("[Server] Started");
}

public override void OnClientConnect()
{
    Debug.Log("[Client] Connected to server");
}
```

### Network Profiler

Unity's Profiler heeft een Network sectie voor:

- Bandwidth usage
- Message frequency
- Connection status

## Veel Voorkomende Problemen

### 1. "Command/Rpc function not found"

**Oorzaak**: Method niet correct gemarkeerd als Command/ClientRpc
**Oplossing**: Controleer [Command] en [ClientRpc] attributes

### 2. "Trying to send command for object without authority"

**Oorzaak**: Client probeert Command te sturen voor object waar het geen authority over heeft
**Oplossing**: Controleer `hasAuthority` voor commands

### 3. "Player prefab not assigned"

**Oorzaak**: PlayerPrefab niet ingesteld in NetworkManager
**Oplossing**: Wijs Player prefab toe in NetworkManager inspector

### 4. "NetworkIdentity not found"

**Oorzaak**: GameObject heeft geen NetworkIdentity component
**Oplossing**: Voeg NetworkIdentity toe aan alle netwerk objecten

## Deployment

### Local Testing

1. Build als Standalone
2. Start één als Host
3. Start andere als Client
4. Verbind via localhost (127.0.0.1)

### Server Deployment

Voor dedicated server:

1. Build with "Server Build" enabled
2. Deploy op cloud server (AWS, DigitalOcean, etc.)
3. Open TCP poorten (default 7777)
4. Configure firewall rules

## Volgende Stappen

Met Mirror Networking geïnstalleerd kun je nu:

1. **Test Basic Multiplayer**: Build en test lokaal
2. **Add More Players**: Test met meerdere clients
3. **Implement Combat**: Server-authoritative combat systeem
4. **Add Persistence**: Database integratie voor player saves
5. **Scale Up**: Performance optimizations voor meer spelers

## Resources

- [Mirror Documentation](https://mirror-networking.com/docs/)
- [Mirror GitHub](https://github.com/vis2k/Mirror)
- [Mirror Discord](https://discord.gg/N9QVxbM)
- [Unity Netcode Guide](https://docs.unity3d.com/Manual/UNet.html)

---

Mirror Networking geeft je een solide basis voor je Unity 3D MMORPG! 🎮🌐