import { CopyButton } from '../../components/CopyButton'

const serverUrl = 'https://ayshort.cc/mcp'
const demoCode = 'ayshort-demo'
const examplePrompt = `Use AyShort to tell me how many times ${demoCode} was opened.`
const textLink = 'rounded-sm font-medium text-primary underline underline-offset-4 hover:text-primary-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-focus'
const screenshotLink = 'block overflow-hidden rounded-lg border border-border/35 focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus'

export function McpIntegrationPage() {
  return (
    <main className="mx-auto max-w-3xl px-6 py-12 sm:py-18">
      <h1 className="text-4xl font-bold tracking-tight sm:text-6xl">Use AyShort in ChatGPT</h1>
      <p className="mt-4 max-w-xl text-lg leading-relaxed text-muted">
        Ask ChatGPT how many times the AyShort demo link was opened and when it was last accessed.
      </p>
      <div className="mt-6 flex flex-wrap items-center gap-x-5 gap-y-2">
        <a
          href="#connect-to-chatgpt"
          className="inline-flex min-h-12 items-center rounded-lg bg-primary px-5 py-3 font-semibold text-white hover:bg-primary-hover focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-focus"
        >
          Try it in ChatGPT
        </a>
        <a className={`inline-flex min-h-11 items-center ${textLink}`} href={`/stats?code=${demoCode}`}>
          View demo stats
        </a>
      </div>

      <section className="mt-12" aria-labelledby="demo-heading">
        <h2 id="demo-heading" className="text-2xl font-bold tracking-tight">The same stats in both places</h2>
        <p className="mt-2 leading-relaxed text-muted">
          In this example, both views showed six recorded opens for <code>{demoCode}</code>, with the latest at 17:08 Paris time on December 6, 2026.
        </p>
        <div className="mt-4 grid gap-4 sm:grid-cols-2">
          <figure className="min-w-0 rounded-xl border border-border/40 bg-surface p-3">
            <figcaption className="mb-2 px-1 text-sm font-semibold">In ChatGPT</figcaption>
            <a className={`${screenshotLink} flex aspect-[1343/740] items-center bg-[#101010]`} href="/mcp-guide/chatgpt-stats.png">
              <img src="/mcp-guide/chatgpt-stats.png" alt="Full ChatGPT screenshot showing AyShort’s reply with six recorded opens." width="1449" height="487" className="h-auto w-full" />
            </a>
          </figure>
          <figure className="min-w-0 rounded-xl border border-border/40 bg-surface p-3">
            <figcaption className="mb-2 px-1 text-sm font-semibold">On AyShort</figcaption>
            <a className={`${screenshotLink} aspect-[1343/740]`} href="/mcp-guide/ayshort-stats.png">
              <img src="/mcp-guide/ayshort-stats.png" alt="Full AyShort screenshot showing six recorded accesses and the matching last access time." width="1343" height="1535" className="h-auto w-full -translate-y-[42.65%]" />
            </a>
          </figure>
        </div>
      </section>

      <section id="connect-to-chatgpt" className="mt-12 scroll-mt-6 border-t border-border/40 pt-8" aria-labelledby="setup-heading" tabIndex={-1}>
        <h2 id="setup-heading" className="text-2xl font-bold tracking-tight">Connect to ChatGPT</h2>
        <p className="mt-2 max-w-xl leading-relaxed text-muted">
          On ChatGPT web, use an account or workspace that allows custom MCP servers. The public AyShort integration gives read-only access to the demo link.
        </p>
        <ol className="mt-6 list-decimal space-y-6 pl-6 marker:font-semibold marker:text-primary">
          <li className="pl-1">
            <h3 className="font-semibold">Add a custom MCP server</h3>
            <p className="mt-1 leading-relaxed text-muted">
              Open <a className={textLink} href="https://chatgpt.com/plugins">ChatGPT Plugins</a>, then choose <strong>Add</strong> and <strong>Add custom MCP server</strong>.
            </p>
            <a className={`mt-3 ${screenshotLink}`} href="/mcp-guide/chatgpt-plugins.png">
              <img src="/mcp-guide/chatgpt-plugins.png" alt="Full screenshot of the Plugins Add menu with Add custom MCP server." width="1604" height="378" loading="lazy" className="h-auto w-full" />
            </a>
          </li>
          <li className="pl-1">
            <h3 className="font-semibold">Enter the AyShort connection details</h3>
            <div className="mt-2 grid items-start gap-4 sm:grid-cols-2">
              <div className="min-w-0">
                <p className="leading-relaxed text-muted">
                  Name it <strong>AyShort</strong>. Under Connection, select <strong>Server URL</strong> and paste this address.
                </p>
                <div className="mt-3 rounded-lg border border-border/40 bg-surface p-3">
                  <code className="mb-2 block text-sm [overflow-wrap:anywhere]">{serverUrl}</code>
                  <CopyButton value={serverUrl} label="Copy URL" item="server URL" />
                </div>
                <p className="mt-3 leading-relaxed text-muted">
                  Select <strong>No authentication</strong>. Review the notice, acknowledge it, then choose <strong>Create as a plugin</strong>.
                </p>
              </div>
              <a className={screenshotLink} href="/mcp-guide/chatgpt-setup.png">
                <img src="/mcp-guide/chatgpt-setup.png" alt="Full setup form with AyShort, its server URL, and No authentication selected." width="1064" height="1163" loading="lazy" className="h-auto w-full" />
              </a>
            </div>
          </li>
          <li className="pl-1">
            <h3 className="font-semibold">Connect AyShort and ask for the demo stats</h3>
            <div className="mt-2 grid items-start gap-4 sm:grid-cols-[minmax(0,1fr)_12rem]">
              <div className="min-w-0">
                <p className="leading-relaxed text-muted">
                  Select <strong>Connect AyShort</strong> when prompted. In a new chat, type <strong>@</strong>, select <strong>AyShort</strong>, and send this prompt.
                </p>
                <div className="mt-3 rounded-lg border border-border/40 bg-surface p-3">
                  <p className="mb-2 leading-relaxed">{examplePrompt}</p>
                  <CopyButton value={examplePrompt} label="Copy prompt" item="example prompt" />
                </div>
              </div>
              <figure className="w-full max-w-48 sm:col-start-2 sm:row-start-1 sm:row-span-2">
                <a className={screenshotLink} href="/mcp-guide/chatgpt-connect.png">
                  <img src="/mcp-guide/chatgpt-connect.png" alt="Full screenshot of the ChatGPT dialog with the AyShort icon and Connect AyShort button." width="582" height="1090" loading="lazy" className="h-auto w-full" />
                </a>
                <figcaption className="mt-2 text-sm text-muted">AyShort’s connection screen</figcaption>
              </figure>
              <a className={`${screenshotLink} sm:col-start-1 sm:row-start-2`} href="/mcp-guide/chatgpt-picker.png">
                <img src="/mcp-guide/chatgpt-picker.png" alt="Full screenshot of AyShort in the ChatGPT plugin picker." width="1370" height="593" loading="lazy" className="h-auto w-full" />
              </a>
            </div>
          </li>
        </ol>
      </section>

      <section className="mt-12 border-t border-border/40 pt-6" aria-labelledby="developer-heading">
        <h2 id="developer-heading" className="text-lg font-semibold">For developers</h2>
        <p className="mt-2 leading-relaxed text-muted">
          The public MCP endpoint uses Streamable HTTP. Its <code>get_link_stats</code> tool accepts <code>{demoCode}</code> and calls the same stats service as the website.
        </p>
        <a className={`mt-1 inline-flex min-h-11 items-center text-sm ${textLink}`} href="https://github.com/LaouadAyoub/AyShort/blob/master/docs/mcp.md#hosted-read-only-demo">
          Read the MCP integration guide
        </a>
      </section>
    </main>
  )
}
