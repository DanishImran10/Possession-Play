// Lets browsers reach the PlayFab game servers from https pages.
// The browser connects to wss://<this worker>/<sessionId>, and gets forwarded to the game server running that session.

const SESSION_PATH = /^\/([0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12})\/?$/i;

// The game server only reads these, and has a small buffer for the whole request
const FORWARDED_HEADERS = ["Upgrade", "Connection", "Sec-WebSocket-Key", "Sec-WebSocket-Version"];

const TOKEN_REFRESH_MARGIN_MS = 5 * 60 * 1000;

// Kept between requests for as long as Cloudflare keeps this worker running
let cachedToken = null;

export default {
  async fetch(request, env) {
    const match = new URL(request.url).pathname.match(SESSION_PATH);
    if (!match)
      return new Response("Not found", { status: 404 });

    if (request.headers.get("Upgrade")?.toLowerCase() !== "websocket")
      return new Response("Expected a WebSocket connection", { status: 426 });

    try {
      const serverUrl = await getServerUrl(match[1], env);
      if (!serverUrl)
        return new Response("Game server not found", { status: 404 });

      const headers = new Headers();
      for (const name of FORWARDED_HEADERS) {
        const value = request.headers.get(name);
        if (value)
          headers.set(name, value);
      }

      return await fetch(serverUrl, { headers });
    } catch (error) {
      console.error(`Session ${match[1]}: ${error.message}`);
      return new Response("Could not reach the game server", { status: 502 });
    }
  },
};

async function getServerUrl(sessionId, env) {
  const { status, body } = await callPlayFab(env, "/MultiplayerServer/GetMultiplayerServerDetails",
    { "X-EntityToken": await getEntityToken(env) }, { SessionId: sessionId });

  if (body.error === "MultiplayerServerNotFound")
    return null;

  if (status !== 200) {
    cachedToken = null;     // It may have been rejected, so the next attempt should get a new one
    throw new Error(`Server details request failed: ${status} ${body.error}`);
  }

  const port = body.data.Ports.find((port) => port.Name === env.GAME_PORT_NAME);
  if (!port)
    throw new Error(`The server has no port named ${env.GAME_PORT_NAME}`);
  if (port.Protocol !== "TCP")
    throw new Error(`Port ${env.GAME_PORT_NAME} is ${port.Protocol}, but has to be TCP`);

  return `http://${body.data.FQDN}:${port.Num}/`;
}

async function getEntityToken(env) {
  if (cachedToken && Date.now() < cachedToken.expiresAt - TOKEN_REFRESH_MARGIN_MS)
    return cachedToken.value;

  const { status, body } = await callPlayFab(env, "/Authentication/GetEntityToken",
    { "X-SecretKey": env.PLAYFAB_SECRET_KEY }, {});

  if (status !== 200)
    throw new Error(`Entity token request failed: ${status} ${body.error}`);

  cachedToken = { value: body.data.EntityToken, expiresAt: Date.parse(body.data.TokenExpiration) };
  return cachedToken.value;
}

async function callPlayFab(env, path, headers, payload) {
  const response = await fetch(env.PLAYFAB_API_URL + path, {
    method: "POST",
    headers: { "Content-Type": "application/json", ...headers },
    body: JSON.stringify(payload),
  });

  // Some error replies have no body at all
  const text = await response.text();
  return { status: response.status, body: text ? JSON.parse(text) : {} };
}
