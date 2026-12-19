import React, { useEffect, useMemo, useState } from 'react';
import {
  Check,
  Clock,
  Code2,
  Copy,
  FileCode2,
  History,
  KeyRound,
  Lock,
  Play,
  RefreshCw,
  ShieldAlert,
  ShieldCheck,
  Sparkles,
} from 'lucide-react';

const SERVICES = [
  { label: 'OPAOService (/OPAOService.svc)', url: '/OPAOService.svc' },
];

interface WsdlField {
  name: string;
  type: string;
  ns: string;
}

interface WsdlOperation {
  name: string;
  soapAction: string;
  targetNamespace: string;
  requestWrapperName: string;
  paramName: string;
  fields: WsdlField[];
}

interface RequestHistoryItem {
  id: string;
  operation: string;
  status: number;
  durationMs: number;
  timestamp: string;
  traceId?: string;
}

function formatXml(xml: string): string {
  try {
    const PADDING = '  ';
    const reg = /(>)(<)(\/*)/g;
    let formatted = '';
    let pad = 0;
    const cleaned = xml.replace(reg, '$1\r\n$2$3');
    cleaned.split('\r\n').forEach((node) => {
      let indent = 0;
      if (node.match(/.+<\/\w[^>]*>$/)) {
        indent = 0;
      } else if (node.match(/^<\/\w/)) {
        if (pad !== 0) pad -= 1;
      } else if (node.match(/^<\w([^>]*[^/])?>.*$/)) {
        indent = 1;
      }
      formatted += PADDING.repeat(pad) + node + '\n';
      pad += indent;
    });
    return formatted.trim();
  } catch {
    return xml;
  }
}

export default function SoapTester() {
  const [selectedServiceUrl, setSelectedServiceUrl] = useState<string>(SERVICES[0].url);
  const [operations, setOperations] = useState<WsdlOperation[]>([]);
  const [selectedOp, setSelectedOp] = useState<WsdlOperation | null>(null);
  const [formValues, setFormValues] = useState<Record<string, string>>({});
  const [mode, setMode] = useState<'form' | 'raw'>('form');
  const [rawXml, setRawXml] = useState<string>('');
  const [bearerToken, setBearerToken] = useState<string>(
    () => sessionStorage.getItem('opao_bearer_token') || ''
  );

  // Quick Authenticate modal/bar state
  const [authEmail, setAuthEmail] = useState('');
  const [authPassword, setAuthPassword] = useState('');
  const [authLoading, setAuthLoading] = useState(false);
  const [authMessage, setAuthMessage] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  // Response state
  const [responseXml, setResponseXml] = useState<string>('');
  const [httpStatus, setHttpStatus] = useState<number | null>(null);
  const [durationMs, setDurationMs] = useState<number | null>(null);
  const [traceId, setTraceId] = useState<string>('');
  const [loading, setLoading] = useState<boolean>(false);
  const [wsdlLoading, setWsdlLoading] = useState<boolean>(false);
  const [wsdlError, setWsdlError] = useState<string>('');
  const [copied, setCopied] = useState<boolean>(false);
  const [history, setHistory] = useState<RequestHistoryItem[]>([]);

  const loadWsdl = async (url: string) => {
    setWsdlLoading(true);
    setWsdlError('');
    setOperations([]);
    setSelectedOp(null);
    setFormValues({});

    try {
      const res = await fetch(`${url}?singleWsdl`);
      if (!res.ok) throw new Error(`HTTP ${res.status} loading WSDL`);

      const xmlText = await res.text();
      const doc = new DOMParser().parseFromString(xmlText, 'text/xml');
      const targetNamespace =
        doc.documentElement.getAttribute('targetNamespace') || 'http://orleansassessors.com';

      const actionMap: Record<string, string> = {};
      Array.from(doc.getElementsByTagNameNS('*', 'operation')).forEach((op) => {
        const name = op.getAttribute('name');
        const soapOp = op.getElementsByTagNameNS('*', 'operation')[0];
        const action = soapOp?.getAttribute('soapAction');
        if (name && action) actionMap[name] = action;
      });

      const complexTypes: Record<string, { ns: string; base?: string; fields: WsdlField[] }> = {};
      Array.from(doc.getElementsByTagNameNS('*', 'schema')).forEach((schema) => {
        const ns = schema.getAttribute('targetNamespace') || targetNamespace;
        Array.from(schema.getElementsByTagNameNS('*', 'complexType')).forEach((ct) => {
          const typeName = ct.getAttribute('name');
          if (!typeName) return;

          const extension = ct.getElementsByTagNameNS('*', 'extension')[0];
          const rawBase = extension?.getAttribute('base');
          const base = rawBase?.includes(':') ? rawBase.split(':')[1] : rawBase || undefined;

          const fields: WsdlField[] = [];
          Array.from(ct.getElementsByTagNameNS('*', 'element')).forEach((el) => {
            const fname = el.getAttribute('name');
            const ftype = el.getAttribute('type') || 'string';
            if (fname) fields.push({ name: fname, type: ftype, ns });
          });

          complexTypes[typeName] = { ns, base, fields };
        });
      });

      const resolveAllFields = (typeName: string): WsdlField[] => {
        const current = complexTypes[typeName];
        if (!current) return [];
        const baseFields = current.base ? resolveAllFields(current.base) : [];
        return [...baseFields, ...current.fields];
      };

      const parsedOps: WsdlOperation[] = [];
      Array.from(doc.getElementsByTagNameNS('*', 'schema')).forEach((schema) => {
        Array.from(schema.children).forEach((el) => {
          if (el.localName !== 'element') return;
          const opName = el.getAttribute('name');
          if (!opName || !actionMap[opName]) return;

          const innerParam = el.getElementsByTagNameNS('*', 'element')[0];
          const paramName = innerParam?.getAttribute('name') || '';
          const rawType = innerParam?.getAttribute('type') || '';
          const cleanTypeName = rawType.includes(':') ? rawType.split(':')[1] : rawType;

          parsedOps.push({
            name: opName,
            soapAction: actionMap[opName],
            targetNamespace,
            requestWrapperName: opName,
            paramName,
            fields: cleanTypeName ? resolveAllFields(cleanTypeName) : [],
          });
        });
      });

      setOperations(parsedOps);
      if (parsedOps.length > 0) setSelectedOp(parsedOps[0]);
    } catch (err: unknown) {
      setWsdlError(err instanceof Error ? err.message : String(err));
    } finally {
      setWsdlLoading(false);
    }
  };

  useEffect(() => {
    loadWsdl(selectedServiceUrl);
  }, [selectedServiceUrl]);

  const generatedEnvelope = useMemo(() => {
    if (!selectedOp) return '';
    const hasFields = selectedOp.fields.length > 0 && selectedOp.paramName;
    const fieldsXml = selectedOp.fields
      .map((f) => `        <${f.name} xmlns="${f.ns}">${formValues[f.name] ?? ''}</${f.name}>`)
      .join('\n');

    const bodyInner = hasFields
      ? `    <tns:${selectedOp.requestWrapperName}>
      <tns:${selectedOp.paramName}>
${fieldsXml}
      </tns:${selectedOp.paramName}>
    </tns:${selectedOp.requestWrapperName}>`
      : `    <tns:${selectedOp.requestWrapperName} />`;

    return `<?xml version="1.0" encoding="utf-8"?>
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/"
                  xmlns:tns="${selectedOp.targetNamespace}">
  <soapenv:Header />
  <soapenv:Body>
${bodyInner}
  </soapenv:Body>
</soapenv:Envelope>`;
  }, [selectedOp, formValues]);

  useEffect(() => {
    if (mode === 'form') {
      setRawXml(generatedEnvelope);
    }
  }, [generatedEnvelope, mode]);

  const handleAcquireToken = async (e: React.FormEvent) => {
    e.preventDefault();
    setAuthLoading(true);
    setAuthMessage(null);
    try {
      const res = await fetch('/api/v1/auth/authenticate', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email: authEmail, password: authPassword }),
      });
      const data = await res.json();
      if (!res.ok || !data.token) {
        throw new Error(data.message || `HTTP ${res.status} authentication failed`);
      }
      setBearerToken(data.token);
      sessionStorage.setItem('opao_bearer_token', data.token);
      setAuthMessage({ type: 'ok', text: `Token acquired for ${data.email} (${data.role})` });
      setAuthPassword('');
    } catch (err: unknown) {
      setAuthMessage({
        type: 'err',
        text: err instanceof Error ? err.message : 'Authentication failed',
      });
    } finally {
      setAuthLoading(false);
    }
  };

  const handleInvoke = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedOp) return;

    setLoading(true);
    setHttpStatus(null);
    setDurationMs(null);
    setTraceId('');

    const envelopeToSend = mode === 'raw' ? rawXml : generatedEnvelope;
    const headers: Record<string, string> = {
      'Content-Type': 'text/xml; charset=utf-8',
      SOAPAction: `"${selectedOp.soapAction}"`,
    };
    if (bearerToken.trim()) {
      headers['Authorization'] = `Bearer ${bearerToken.trim()}`;
    }

    const start = performance.now();
    try {
      const res = await fetch(selectedServiceUrl, {
        method: 'POST',
        headers,
        body: envelopeToSend,
      });
      const elapsed = Math.round(performance.now() - start);
      const text = await res.text();
      const respTraceId = res.headers.get('X-Trace-Id') || '';

      setHttpStatus(res.status);
      setDurationMs(elapsed);
      setTraceId(respTraceId);
      setResponseXml(formatXml(text));

      // If user called SOAP Authenticate directly, auto-capture the returned <Token>
      const tokenMatch = text.match(/<(?:\w+:)?Token>([^<]+)<\/(?:\w+:)?Token>/i);
      if (selectedOp.name.toLowerCase() === 'authenticate' && tokenMatch?.[1]) {
        setBearerToken(tokenMatch[1]);
        sessionStorage.setItem('opao_bearer_token', tokenMatch[1]);
      }

      setHistory((prev) => [
        {
          id: crypto.randomUUID(),
          operation: selectedOp.name,
          status: res.status,
          durationMs: elapsed,
          timestamp: new Date().toLocaleTimeString(),
          traceId: respTraceId,
        },
        ...prev.slice(0, 9),
      ]);
    } catch (err: unknown) {
      setResponseXml(err instanceof Error ? err.message : String(err));
    } finally {
      setLoading(false);
    }
  };

  const copyResponse = async () => {
    if (!responseXml) return;
    await navigator.clipboard.writeText(responseXml);
    setCopied(true);
    setTimeout(() => setCopied(false), 1800);
  };

  const isAuthOp = selectedOp?.name.toLowerCase() === 'authenticate';

  return (
    <div className="max-w-7xl mx-auto space-y-6">
      {/* Header Banner */}
      <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 bg-slate-900 border border-slate-800 rounded-xl p-5">
        <div>
          <div className="flex items-center gap-2.5">
            <div className="p-2 rounded-lg bg-indigo-500/20 text-indigo-400">
              <Code2 className="w-5 h-5" />
            </div>
            <div>
              <h2 className="text-lg font-bold text-white tracking-tight">
                CoreWCF Enterprise SOAP Workbench
              </h2>
              <p className="text-xs text-slate-400">
                Auto-discovers WSDL contracts, enforces JWT Bearer authentication, and inspects SOAP envelopes
              </p>
            </div>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <select
            value={selectedServiceUrl}
            onChange={(e) => setSelectedServiceUrl(e.target.value)}
            className="bg-slate-950 border border-slate-700 text-slate-200 text-xs rounded-lg px-3 py-2 focus:outline-none focus:border-indigo-500"
          >
            {SERVICES.map((svc) => (
              <option key={svc.url} value={svc.url}>
                {svc.label}
              </option>
            ))}
          </select>

          <button
            type="button"
            onClick={() => loadWsdl(selectedServiceUrl)}
            disabled={wsdlLoading}
            className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg text-xs font-medium bg-slate-800 hover:bg-slate-700 text-slate-200 border border-slate-700 transition cursor-pointer"
          >
            <RefreshCw className={`w-3.5 h-3.5 ${wsdlLoading ? 'animate-spin' : ''}`} />
            Reload WSDL
          </button>

          <a
            href={`${selectedServiceUrl}?singleWsdl`}
            target="_blank"
            rel="noreferrer"
            className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg text-xs font-medium bg-indigo-600/20 hover:bg-indigo-600/30 text-indigo-300 border border-indigo-500/30 transition"
          >
            <FileCode2 className="w-3.5 h-3.5" />
            View ?singleWsdl
          </a>
        </div>
      </div>

      {/* Bearer Token Auth Strip */}
      <div className="bg-slate-900 border border-slate-800 rounded-xl p-4 space-y-3">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            {bearerToken ? (
              <ShieldCheck className="w-4 h-4 text-emerald-400" />
            ) : (
              <ShieldAlert className="w-4 h-4 text-amber-400" />
            )}
            <span className="text-xs font-semibold text-white">
              CoreWCF Pre-Execution JWT Token Guard
            </span>
            <span
              className={`text-[10px] px-2 py-0.5 rounded-full font-semibold ${
                bearerToken
                  ? 'bg-emerald-500/20 text-emerald-300'
                  : 'bg-amber-500/20 text-amber-300'
              }`}
            >
              {bearerToken ? 'Bearer Token Attached' : 'No Token (Protected ops will return 401)'}
            </span>
          </div>

          {bearerToken && (
            <button
              type="button"
              onClick={() => {
                setBearerToken('');
                sessionStorage.removeItem('opao_bearer_token');
              }}
              className="text-[11px] text-slate-400 hover:text-red-400 cursor-pointer"
            >
              Clear Token
            </button>
          )}
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-2 gap-3">
          <div>
            <label className="block text-[11px] font-medium text-slate-400 mb-1">
              Authorization Bearer Token (sent in HTTP header)
            </label>
            <div className="relative">
              <Lock className="w-3.5 h-3.5 text-slate-500 absolute left-3 top-2.5" />
              <input
                type="password"
                value={bearerToken}
                onChange={(e) => {
                  setBearerToken(e.target.value);
                  sessionStorage.setItem('opao_bearer_token', e.target.value);
                }}
                placeholder="Paste JWT token or acquire one via /authenticate..."
                className="w-full bg-slate-950 border border-slate-700 rounded-lg pl-8 pr-3 py-1.5 text-xs text-slate-200 font-mono focus:outline-none focus:border-indigo-500"
              />
            </div>
          </div>

          <form onSubmit={handleAcquireToken} className="flex flex-wrap sm:flex-nowrap items-end gap-2">
            <div className="flex-1 min-w-[140px]">
              <label className="block text-[11px] font-medium text-slate-400 mb-1">
                Quick Acquire via /api/v1/auth/authenticate
              </label>
              <input
                type="email"
                value={authEmail}
                onChange={(e) => setAuthEmail(e.target.value)}
                placeholder="root@opao.local"
                required
                className="w-full bg-slate-950 border border-slate-700 rounded-lg px-2.5 py-1.5 text-xs text-slate-200 focus:outline-none focus:border-indigo-500"
              />
            </div>
            <div className="flex-1 min-w-[120px]">
              <input
                type="password"
                value={authPassword}
                onChange={(e) => setAuthPassword(e.target.value)}
                placeholder="Password"
                required
                className="w-full bg-slate-950 border border-slate-700 rounded-lg px-2.5 py-1.5 text-xs text-slate-200 focus:outline-none focus:border-indigo-500"
              />
            </div>
            <button
              type="submit"
              disabled={authLoading}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold bg-emerald-600 hover:bg-emerald-500 text-white transition cursor-pointer shrink-0"
            >
              <KeyRound className="w-3.5 h-3.5" />
              {authLoading ? 'Signing...' : 'Get Token'}
            </button>
          </form>
        </div>

        {authMessage && (
          <p
            className={`text-xs ${
              authMessage.type === 'ok' ? 'text-emerald-400' : 'text-red-400'
            }`}
          >
            {authMessage.text}
          </p>
        )}
      </div>

      {wsdlError && (
        <div className="bg-red-950/60 border border-red-700/60 text-red-200 rounded-xl p-4 text-xs">
          <strong>WSDL Discovery Error:</strong> {wsdlError}
        </div>
      )}

      {/* Main Split Workbench */}
      <div className="grid grid-cols-1 xl:grid-cols-12 gap-6">
        {/* Left: Operations + Request Builder */}
        <div className="xl:col-span-6 bg-slate-900 border border-slate-800 rounded-xl flex flex-col overflow-hidden">
          <div className="p-4 border-b border-slate-800 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-2">
              <span className="text-xs font-semibold uppercase tracking-wider text-slate-400">
                Operation
              </span>
              <select
                value={selectedOp?.name || ''}
                onChange={(e) => {
                  const found = operations.find((o) => o.name === e.target.value) || null;
                  setSelectedOp(found);
                  setFormValues({});
                }}
                className="bg-slate-950 border border-slate-700 text-white text-xs font-semibold rounded-lg px-3 py-1.5 focus:outline-none focus:border-indigo-500"
              >
                {operations.map((op) => (
                  <option key={op.name} value={op.name}>
                    {op.name}
                  </option>
                ))}
              </select>
            </div>

            <div className="inline-flex rounded-lg bg-slate-950 p-0.5 border border-slate-800">
              <button
                type="button"
                onClick={() => setMode('form')}
                className={`px-3 py-1 text-xs font-medium rounded-md transition cursor-pointer ${
                  mode === 'form' ? 'bg-indigo-600 text-white' : 'text-slate-400 hover:text-white'
                }`}
              >
                Form Builder
              </button>
              <button
                type="button"
                onClick={() => setMode('raw')}
                className={`px-3 py-1 text-xs font-medium rounded-md transition cursor-pointer ${
                  mode === 'raw' ? 'bg-indigo-600 text-white' : 'text-slate-400 hover:text-white'
                }`}
              >
                Raw SOAP XML
              </button>
            </div>
          </div>

          {selectedOp && (
            <form onSubmit={handleInvoke} className="p-4 flex-1 flex flex-col justify-between space-y-4">
              <div className="space-y-3">
                <div className="text-[11px] text-slate-400 bg-slate-950/70 border border-slate-800 rounded-lg px-3 py-2 font-mono truncate">
                  <span className="text-indigo-400 font-semibold">SOAPAction:</span> {selectedOp.soapAction}
                </div>

                {mode === 'form' ? (
                  selectedOp.fields.length === 0 ? (
                    <div className="p-4 rounded-lg bg-slate-950/50 border border-slate-800 text-xs text-slate-400 flex items-center gap-2">
                      <Sparkles className="w-4 h-4 text-indigo-400" />
                      This operation takes no request body parameters. Click Invoke Operation to execute.
                    </div>
                  ) : (
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 max-h-[380px] overflow-y-auto pr-1">
                      {selectedOp.fields.map((field) => (
                        <div key={field.name} className={field.name === 'Notes' ? 'sm:col-span-2' : ''}>
                          <label className="block text-xs font-medium text-slate-300 mb-1">
                            {field.name}{' '}
                            <span className="text-[10px] font-mono text-slate-500">({field.type})</span>
                          </label>
                          <input
                            type={field.name.toLowerCase().includes('password') ? 'password' : 'text'}
                            value={formValues[field.name] || ''}
                            onChange={(e) =>
                              setFormValues((prev) => ({ ...prev, [field.name]: e.target.value }))
                            }
                            placeholder={`Enter ${field.name}...`}
                            className="w-full bg-slate-950 border border-slate-700 rounded-lg px-3 py-2 text-xs text-slate-100 focus:outline-none focus:border-indigo-500"
                          />
                        </div>
                      ))}
                    </div>
                  )
                ) : (
                  <textarea
                    value={rawXml}
                    onChange={(e) => setRawXml(e.target.value)}
                    rows={14}
                    spellCheck={false}
                    className="w-full bg-slate-950 border border-slate-700 rounded-lg p-3 text-xs font-mono text-indigo-200 focus:outline-none focus:border-indigo-500"
                  />
                )}
              </div>

              <div className="pt-2 border-t border-slate-800 flex items-center justify-between gap-3">
                <span className="text-[11px] text-slate-500">
                  {isAuthOp
                    ? 'Public SOAP operation (auto-captures JWT Token on success)'
                    : 'Protected SOAP operation (validated before CoreWCF)'}
                </span>
                <button
                  type="submit"
                  disabled={loading}
                  className="inline-flex items-center gap-2 px-5 py-2.5 rounded-lg text-xs font-semibold bg-indigo-600 hover:bg-indigo-500 text-white shadow-lg shadow-indigo-900/40 disabled:opacity-50 transition cursor-pointer"
                >
                  <Play className="w-3.5 h-3.5" />
                  {loading ? 'Invoking...' : 'Invoke Operation'}
                </button>
              </div>
            </form>
          )}
        </div>

        {/* Right: Response Inspector + History */}
        <div className="xl:col-span-6 flex flex-col gap-4">
          <div className="bg-slate-900 border border-slate-800 rounded-xl flex flex-col flex-1 overflow-hidden">
            <div className="p-4 border-b border-slate-800 flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-2.5">
                <span className="text-xs font-semibold uppercase tracking-wider text-slate-400">
                  SOAP Response
                </span>
                {httpStatus !== null && (
                  <span
                    className={`px-2 py-0.5 rounded-full text-[11px] font-bold ${
                      httpStatus >= 200 && httpStatus < 300
                        ? 'bg-emerald-500/20 text-emerald-300'
                        : httpStatus === 401 || httpStatus === 403
                          ? 'bg-amber-500/20 text-amber-300'
                          : 'bg-red-500/20 text-red-300'
                    }`}
                  >
                    HTTP {httpStatus}
                  </span>
                )}
                {durationMs !== null && (
                  <span className="inline-flex items-center gap-1 text-[11px] text-slate-400">
                    <Clock className="w-3 h-3" /> {durationMs} ms
                  </span>
                )}
              </div>

              <button
                type="button"
                onClick={copyResponse}
                disabled={!responseXml}
                className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-md text-xs text-slate-300 hover:text-white bg-slate-800 hover:bg-slate-700 disabled:opacity-40 transition cursor-pointer"
              >
                {copied ? <Check className="w-3.5 h-3.5 text-emerald-400" /> : <Copy className="w-3.5 h-3.5" />}
                {copied ? 'Copied' : 'Copy XML'}
              </button>
            </div>

            {traceId && (
              <div className="px-4 py-1.5 bg-slate-950/60 border-b border-slate-800 text-[11px] font-mono text-slate-400">
                X-Trace-Id: <span className="text-indigo-300">{traceId}</span>
              </div>
            )}

            <pre className="p-4 text-xs font-mono text-emerald-300 bg-slate-950 overflow-auto flex-1 min-h-[280px] max-h-[420px] whitespace-pre-wrap break-words">
              {responseXml || '<!-- Select an operation and click "Invoke Operation" to inspect the SOAP XML response. -->'}
            </pre>
          </div>

          {history.length > 0 && (
            <div className="bg-slate-900 border border-slate-800 rounded-xl p-4">
              <div className="flex items-center gap-2 text-xs font-semibold text-slate-300 mb-2.5">
                <History className="w-3.5 h-3.5 text-indigo-400" />
                Recent Invocations
              </div>
              <div className="space-y-1.5 max-h-36 overflow-y-auto">
                {history.map((item) => (
                  <div
                    key={item.id}
                    className="flex items-center justify-between text-xs bg-slate-950/70 border border-slate-800 rounded-lg px-3 py-1.5"
                  >
                    <span className="font-mono text-slate-200">{item.operation}</span>
                    <div className="flex items-center gap-3 text-[11px]">
                      <span
                        className={
                          item.status >= 200 && item.status < 300 ? 'text-emerald-400' : 'text-amber-400'
                        }
                      >
                        HTTP {item.status}
                      </span>
                      <span className="text-slate-400">{item.durationMs}ms</span>
                      <span className="text-slate-500">{item.timestamp}</span>
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
