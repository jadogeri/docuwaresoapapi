import React, { useEffect, useState } from 'react';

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

export default function SoapTester() {
    const [selectedServiceUrl, setSelectedServiceUrl] = useState<string>(SERVICES[0].url);
    const [operations, setOperations] = useState<WsdlOperation[]>([]);
    const [selectedOp, setSelectedOp] = useState<WsdlOperation | null>(null);
    const [formValues, setFormValues] = useState<Record<string, string>>({});
    const [responseXml, setResponseXml] = useState<string>('');
    const [loading, setLoading] = useState<boolean>(false);

    useEffect(() => {
        async function loadWsdl() {
            setOperations([]);
            setSelectedOp(null);
            setFormValues({});
            setResponseXml('');

            const res = await fetch(`${selectedServiceUrl}?singleWsdl`);
            if (!res.ok) throw new Error(`HTTP ${res.status} loading WSDL`);

            const xmlText = await res.text();
            const doc = new DOMParser().parseFromString(xmlText, 'text/xml');

            const targetNamespace =
                doc.documentElement.getAttribute('targetNamespace') || 'http://tempuri.org/';

            const actionMap: Record<string, string> = {};
            Array.from(doc.getElementsByTagNameNS('*', 'operation')).forEach((op) => {
                const name = op.getAttribute('name');
                const soapOp = op.getElementsByTagNameNS('*', 'operation')[0];
                const action = soapOp?.getAttribute('soapAction');
                if (name && action) actionMap[name] = action;
            });

            const complexTypes: Record<
                string,
                { ns: string; base?: string; fields: WsdlField[] }
            > = {};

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
                    const paramName = innerParam?.getAttribute('name') || 'request';
                    const rawType = innerParam?.getAttribute('type') || '';
                    const cleanTypeName = rawType.includes(':') ? rawType.split(':')[1] : rawType;

                    parsedOps.push({
                        name: opName,
                        soapAction: actionMap[opName],
                        targetNamespace,
                        requestWrapperName: opName,
                        paramName,
                        fields: resolveAllFields(cleanTypeName),
                    });
                });
            });

            setOperations(parsedOps);
            if (parsedOps.length > 0) setSelectedOp(parsedOps[0]);
        }

        loadWsdl().catch((err) => setResponseXml(`Failed to load WSDL: ${err.message || err}`));
    }, [selectedServiceUrl]);

    const handleInvoke = async (e: React.SubmitEvent<HTMLFormElement>) => {
        e.preventDefault();
        if (!selectedOp) return;

        setLoading(true);
        setResponseXml('Invoking...');

        const fieldsXml = selectedOp.fields
            .map((f) => `<${f.name} xmlns="${f.ns}">${formValues[f.name] ?? ''}</${f.name}>`)
            .join('\n          ');

        const soapEnvelope = `<?xml version="1.0" encoding="utf-8"?>
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/"
                  xmlns:tns="${selectedOp.targetNamespace}">
  <soapenv:Header/>
  <soapenv:Body>
    <tns:${selectedOp.requestWrapperName}>
      <tns:${selectedOp.paramName}>
        ${fieldsXml}
      </tns:${selectedOp.paramName}>
    </tns:${selectedOp.requestWrapperName}>
  </soapenv:Body>
</soapenv:Envelope>`;

        try {
            const res = await fetch(selectedServiceUrl, {
                method: 'POST',
                headers: {
                    'Content-Type': 'text/xml; charset=utf-8',
                    SOAPAction: `"${selectedOp.soapAction}"`,
                },
                body: soapEnvelope,
            });
            const text = await res.text();
            setResponseXml(`HTTP ${res.status}\n\n${text}`);
        } catch (err: unknown) {
            setResponseXml(err instanceof Error ? err.message : String(err));
        } finally {
            setLoading(false);
        }
    };

    return (
        <div style={{ maxWidth: 800, margin: '2rem auto', fontFamily: 'system-ui, sans-serif' }}>
            <h2>CoreWCF Automatic WSDL Tester</h2>

            <div style={{ display: 'flex', gap: '1rem', flexWrap: 'wrap' }}>
                <label>
                    <strong>Service: </strong>
                    <select
                        value={selectedServiceUrl}
                        onChange={(e) => setSelectedServiceUrl(e.target.value)}
                    >
                        {SERVICES.map((svc) => (
                            <option key={svc.url} value={svc.url}>
                                {svc.label}
                            </option>
                        ))}
                    </select>
                </label>

                <label>
                    <strong>Operation: </strong>
                    <select
                        value={selectedOp?.name || ''}
                        onChange={(e) => {
                            const found = operations.find((o) => o.name === e.target.value) || null;
                            setSelectedOp(found);
                            setFormValues({});
                        }}
                    >
                        {operations.map((op) => (
                            <option key={op.name} value={op.name}>
                                {op.name}
                            </option>
                        ))}
                    </select>
                </label>
            </div>

            {selectedOp && (
                <form onSubmit={handleInvoke} style={{ marginTop: '1.5rem' }}>
                    {selectedOp.fields.map((field) => (
                        <div key={field.name} style={{ marginBottom: '0.75rem' }}>
                            <label style={{ display: 'block', fontWeight: 600 }}>
                                {field.name} <small style={{ color: '#666' }}>({field.type})</small>
                            </label>
                            <input
                                type="text"
                                style={{ width: '100%', padding: '0.45rem' }}
                                value={formValues[field.name] || ''}
                                onChange={(e) =>
                                    setFormValues((prev) => ({ ...prev, [field.name]: e.target.value }))
                                }
                            />
                        </div>
                    ))}

                    <button
                        type="submit"
                        disabled={loading}
                        style={{
                            padding: '0.6rem 1.2rem',
                            background: '#0066cc',
                            color: '#fff',
                            border: 'none',
                            borderRadius: 4,
                            cursor: 'pointer',
                        }}
                    >
                        {loading ? 'Invoking...' : 'Invoke'}
                    </button>
                </form>
            )}

            <pre
                style={{
                    marginTop: '1.5rem',
                    background: '#1e1e1e',
                    color: '#d4d4d4',
                    padding: '1rem',
                    borderRadius: 6,
                    overflowX: 'auto',
                }}
            >
                {responseXml || 'Click Invoke to call the CoreWCF service.'}
            </pre>
        </div>
    );
}
