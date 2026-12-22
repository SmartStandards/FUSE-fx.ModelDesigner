// react
import React from "react";
import ReactDOM from "react-dom/client";
import "./index.css";
import "./tailwind.css";
import "./App.css";

import { BrowserRouter } from "react-router-dom";

import { QueryClient, QueryClientProvider } from "react-query";

// App
import "./App.css";
import SchemaEditor from "./components/SchemaEditor";

import { SchemaRoot } from "fusefx-modeldescription";
import {
  HostedModel,
  generateCode,
  inWebView,
  loadModel,
  modelFromCode,
  saveModel,
} from "./bl/HttpModelHost";

// Helper to recursively lowercase only the first letter of all object keys
function keysToLowerCase(obj: any): any {
  if (Array.isArray(obj)) {
    return obj.map(keysToLowerCase);
  } else if (obj && typeof obj === "object") {
    return Object.fromEntries(
      Object.entries(obj).map(([k, v]) => [
        k.length > 0 ? k[0].toLowerCase() + k.slice(1) : k,
        keysToLowerCase(v),
      ]),
    );
  }
  return obj;
}

const queryClient = new QueryClient();

/** the strip above the editor when the designer is hosted (no WebView2): file, kind of store, code generation */
const HostBar: React.FC<{
  model: HostedModel | null;
  status: { text: string; error?: boolean } | null;
  busy: boolean;
  onGenerate: () => void;
  onModelFromCode: () => void;
}> = ({ model, status, busy, onGenerate, onModelFromCode }) => (
  <div
    className="flex flex-wrap items-center gap-3 px-3 py-1.5 text-sm border-b
      bg-toolbar dark:bg-toolbarDark border-toolbarBorder dark:border-toolbarBorderDark"
  >
    <span className="font-semibold">Model</span>
    <span className="truncate opacity-80" title={model?.file}>
      {model ? model.file : "loading..."}
    </span>
    {model && (
      <span
        className="rounded-sm px-1.5 py-0.5 text-xs border border-toolbarBorder dark:border-toolbarBorderDark"
        title={
          model.dataStoreKind == "InMemory"
            ? "The generated data store keeps its records in memory (no database)"
            : "The generated data store uses Entity Framework"
        }
      >
        {model.dataStoreKind == "InMemory" ? "in memory" : "Entity Framework"}
      </span>
    )}
    <span
      role="status"
      className={`flex-1 truncate ${status?.error ? "text-red-500" : "opacity-80"}`}
      title={status?.text}
    >
      {status?.text}
    </span>
    <button
      type="button"
      disabled={busy || !model?.exists}
      onClick={onGenerate}
      title={model?.exists ? "Writes the code of the saved model" : "Save the model first"}
      className="px-3 py-1 rounded-sm bg-blue-500 text-white hover:bg-blue-600 disabled:opacity-50"
    >
      Generate code
    </button>
    <button
      type="button"
      disabled={busy}
      onClick={onModelFromCode}
      title="Reads the model from GeneratedEntities.cs"
      className="px-3 py-1 rounded-sm border border-toolbarBorder dark:border-toolbarBorderDark hover:bg-bg4 dark:hover:bg-bg4dark disabled:opacity-50"
    >
      Model from code
    </button>
  </div>
);

function App() {
  const [sr, setSr] = React.useState<SchemaRoot | null>(null);
  const [schemaName, setSchemaName] = React.useState<string>("Test");
  // hosted: the model of the host and the version it was read in
  const hosted: boolean = !inWebView();
  const [model, setModel] = React.useState<HostedModel | null>(null);
  const version = React.useRef<string | null>(null);
  const [status, setStatus] = React.useState<{ text: string; error?: boolean } | null>(null);
  const [busy, setBusy] = React.useState(false);
  // a new key makes the editor start again with the loaded model
  const [editorKey, setEditorKey] = React.useState(0);

  const takeModel = React.useCallback((m: HostedModel) => {
    setModel(m);
    setSchemaName(m.schemaName);
    version.current = m.version;
    setSr(m.content ? keysToLowerCase(JSON.parse(m.content)) : null);
    setEditorKey((k) => k + 1);
  }, []);

  React.useEffect(() => {
    if (!hosted) return;
    loadModel().then(
      (m) => {
        takeModel(m);
        setStatus(m.exists ? null : { text: "New model - it is created when you save it." });
      },
      (e: Error) => setStatus({ text: e.message, error: true }),
    );
  }, [hosted, takeModel]);

  React.useEffect(() => {
    const webview = (window as any).chrome?.webview;
    if (!webview) return;
    const listener = (event: any) => {
      console.log("Received message from host:", event.data);
      let data = JSON.parse(event.data);
      data = keysToLowerCase(data);
      if (data.action && data.action === "setSchemaName") {
        setSchemaName(data.dataJson);
      } else {
        setSr(data);
      }
    };
    webview.addEventListener("message", listener);
    return () => webview.removeEventListener("message", listener);
  }, []);

  const run = async (what: () => Promise<void>) => {
    setBusy(true);
    try {
      await what();
    } catch (e: any) {
      setStatus({ text: e?.message ?? String(e), error: true });
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="h-screen w-full flex flex-col border-0 border-red-400 dark1">
      {hosted && (
        <HostBar
          model={model}
          status={status}
          busy={busy}
          onGenerate={() =>
            run(async () => {
              const { files } = await generateCode();
              setStatus({ text: `${files.length} files written: ` + files.map((f) => f.split(/[\\/]/).pop()).join(", ") });
            })
          }
          onModelFromCode={() =>
            run(async () => {
              takeModel(await modelFromCode());
              setStatus({ text: "Model read from the code." });
            })
          }
        />
      )}
      <SchemaEditor
        key={editorKey}
        onChangeSchema={(s) => {
          if (hosted) {
            run(async () => {
              const saved = await saveModel(JSON.stringify(s, null, 2), version.current);
              version.current = saved.version;
              setModel((m) => (m ? { ...m, exists: true, version: saved.version } : m));
              setStatus({ text: "Saved." });
            });
            return;
          }
          const webview = (window as any).chrome?.webview;
          if (webview) {
            webview.postMessage(
              JSON.stringify({
                action: "save",
                dataJson: JSON.stringify(s),
              }),
            );
          }
        }}
        onChangeSchemaName={(name) => {
          const webview = (window as any).chrome?.webview;
          if (webview) {
            webview.postMessage(
              JSON.stringify({
                action: "changeSchemaName",
                dataJson: JSON.stringify(name),
              }),
            );
          }
          setSchemaName(name);
        }}
        schema={sr}
        schemaName={schemaName}
      ></SchemaEditor>
    </div>
  );
}

const root = ReactDOM.createRoot(
  document.getElementById("root") as HTMLElement,
);
root.render(
  // <React.StrictMode>
  <QueryClientProvider client={queryClient}>
    <App />
  </QueryClientProvider>,
  // </React.StrictMode>,
);

// If you want to start measuring performance in your app, pass a function
// to log results (for example: reportWebVitals(console.log))
// or send to an analytics endpoint. Learn more: https://bit.ly/CRA-vitals

//  export default App;
