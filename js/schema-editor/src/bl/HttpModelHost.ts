/*
 * The model designer hosted by an ASP.NET Core application (FUSE-fx.ModelDesigner.Core, UseModelDesigner):
 * loads and saves the model and generates its code through the interface next to the page
 * ('<page>/api/model', ...). The WinForms app uses WebView2 messages instead.
 */

export interface HostedModel {
  schemaName: string;
  file: string;
  exists: boolean;
  content: string | null;
  version: string | null;
  dataStoreKind: string;
  settings: { [name: string]: string | null };
}

export class ModelHostError extends Error {
  constructor(
    public status: number,
    message: string,
  ) {
    super(message);
  }
}

/** true when the page runs in the WinForms app */
export const inWebView = (): boolean => !!(window as any).chrome?.webview;

const apiUrl = (name: string): string =>
  new URL("api/" + name, document.baseURI).href;

async function call<T>(method: string, name: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch(apiUrl(name), {
      method,
      headers: {
        ...(body === undefined ? {} : { "Content-Type": "application/json" }),
        // changes need it: a foreign page cannot send it without a CORS preflight
        ...(method == "GET" ? {} : { "X-ModelDesigner": "1" }),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new ModelHostError(0, "The host of the model designer does not answer.");
  }
  const result: any = await response.json().catch(() => ({}));
  if (!response.ok)
    throw new ModelHostError(
      response.status,
      result.error ?? `The host answered ${response.status}.`,
    );
  return result as T;
}

export const loadModel = () => call<HostedModel>("GET", "model");

export const saveModel = (content: string, version: string | null) =>
  call<{ version: string }>("PUT", "model", {
    content,
    ...(version ? { version } : {}),
  });

export const generateCode = () =>
  call<{ files: string[] }>("POST", "generate-code");

export const modelFromCode = () => call<HostedModel>("POST", "model-from-code");
