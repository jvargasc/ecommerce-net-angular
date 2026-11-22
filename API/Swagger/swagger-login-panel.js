// Swagger UI login panel (Development only). Program.cs inlines this file into the Swagger page.
// Logs in with POST /api/login (bearer token, not cookies), shows the access token with a Copy button,
// and authorizes Swagger UI with it so "Try it out" calls on [Authorize] endpoints work.
(function () {
  const css = `
    #skinet-login { font-family: sans-serif; max-width: 1460px; margin: 16px auto 0; padding: 12px 20px;
      border: 1px solid #d0d7de; border-radius: 6px; background: #f6f8fa; color: #1f2328; box-sizing: border-box; }
    #skinet-login h3 { margin: 0 0 8px; font-size: 16px; }
    #skinet-login form { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; }
    #skinet-login input { padding: 6px 8px; border: 1px solid #d0d7de; border-radius: 4px; min-width: 200px; }
    #skinet-login button { padding: 6px 12px; border: 0; border-radius: 4px; background: #49cc90; color: #fff;
      font-weight: bold; cursor: pointer; }
    #skinet-login button.secondary { background: #61affe; }
    #skinet-login .status { margin: 8px 0 0; font-size: 13px; }
    #skinet-login .status.error { color: #cf222e; }
    #skinet-login textarea { width: 100%; height: 70px; margin-top: 8px; font-family: monospace; font-size: 12px;
      box-sizing: border-box; resize: vertical; }
    #skinet-login .token-row { display: none; }
  `;

  function render() {
    const root = document.getElementById('swagger-ui');
    if (!root || document.getElementById('skinet-login')) return;

    const style = document.createElement('style');
    style.textContent = css;
    document.head.appendChild(style);

    const panel = document.createElement('div');
    panel.id = 'skinet-login';
    panel.innerHTML = `
      <h3>Login</h3>
      <form>
        <input name="email" type="email" placeholder="Email (e.g. admin@test.com)" autocomplete="username" required>
        <input name="password" type="password" placeholder="Password" autocomplete="current-password" required>
        <button type="submit">Log in</button>
      </form>
      <p class="status"></p>
      <div class="token-row">
        <textarea readonly></textarea>
        <button type="button" class="secondary copy">Copy token</button>
      </div>
    `;
    root.parentNode.insertBefore(panel, root);

    const form = panel.querySelector('form');
    const status = panel.querySelector('.status');
    const tokenRow = panel.querySelector('.token-row');
    const tokenBox = panel.querySelector('textarea');
    const copyButton = panel.querySelector('.copy');

    function setStatus(text, isError) {
      status.textContent = text;
      status.classList.toggle('error', !!isError);
    }

    form.addEventListener('submit', async (event) => {
      event.preventDefault();
      setStatus('Logging in...');
      tokenRow.style.display = 'none';
      try {
        const response = await fetch('/api/login', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ email: form.email.value, password: form.password.value })
        });
        if (!response.ok) {
          setStatus(`Login failed (${response.status}). Check the email and password.`, true);
          return;
        }
        const result = await response.json();
        tokenBox.value = result.accessToken;
        tokenRow.style.display = 'block';

        const expires = new Date(Date.now() + result.expiresIn * 1000).toLocaleTimeString();
        let authorized = false;
        if (window.ui && window.ui.authActions) {
          window.ui.authActions.authorize({
            Bearer: { name: 'Bearer', schema: { type: 'http', scheme: 'bearer' }, value: result.accessToken }
          });
          authorized = true;
        }
        setStatus(`Logged in as ${form.email.value}. Token expires at ${expires}.` +
          (authorized ? ' Swagger is now authorized with it.' : ' Paste it into Authorize.'));
      } catch (error) {
        setStatus(`Login request failed: ${error.message}`, true);
      }
    });

    copyButton.addEventListener('click', async () => {
      try {
        await navigator.clipboard.writeText(tokenBox.value);
      } catch {
        tokenBox.select();
        document.execCommand('copy');
      }
      copyButton.textContent = 'Copied!';
      setTimeout(() => (copyButton.textContent = 'Copy token'), 1500);
    });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', render);
  } else {
    render();
  }
})();
