// Generates one set of C# models, shared across the eight HDF document types.
import { readFileSync, writeFileSync } from 'node:fs';
import { quicktype, InputData, JSONSchemaInput, FetchingJSONSchemaStore } from 'quicktype-core';

const [schemaDir, outFile] = process.argv.slice(2);
const documents = {
  results: 'HdfResults', baseline: 'HdfBaseline', comparison: 'HdfComparison', system: 'HdfSystem',
  plan: 'HdfPlan', amendments: 'HdfAmendments', 'evidence-package': 'HdfEvidencePackage',
  'requirement-change-event': 'HdfRequirementChangeEvent',
};

// quicktype 23 cannot name a bare primitive beside a $ref in oneOf, nor a boolean const.
// The validators, generated from the untouched schemas, still enforce both.
function relax(node) {
  if (node === null || typeof node !== 'object') return node;
  if (Array.isArray(node)) return node.map(relax);
  let o = node;
  if (o.type === 'boolean' && 'const' in o) { o = { ...o }; delete o.const; }
  if (Array.isArray(o.oneOf) && o.oneOf.some(i => i.type && !i.$ref) && o.oneOf.some(i => i.$ref)) {
    o = { ...o }; delete o.oneOf;
  }
  return Object.fromEntries(Object.entries(o).map(([k, v]) => [k, relax(v)]));
}

const input = new JSONSchemaInput(new FetchingJSONSchemaStore());
for (const [file, name] of Object.entries(documents)) {
  const schema = JSON.parse(readFileSync(`${schemaDir}/hdf-${file}.schema.json`, 'utf8'));
  await input.addSource({ name, schema: JSON.stringify(relax(schema)) });
}
const inputData = new InputData();
inputData.addInput(input);

const { lines } = await quicktype({
  inputData, lang: 'csharp',
  // Date-times and UUIDs stay strings so the wire value survives a round trip.
  inferDateTimes: false, inferUuids: false,
  rendererOptions: { framework: 'SystemTextJson', namespace: 'CyberAus.Trex.Hdf' },
});
// Drop quicktype's FromJson/ToJson entry points (they would bypass schema validation) and the
// date converters, which are unused without date inference and unavailable on netstandard2.1.
function cut(text, from, to) {
  const start = text.indexOf(from), end = text.indexOf(to);
  if (start < 0 || end <= start) throw new Error(`quicktype output changed: cannot cut ${from}`);
  return text.slice(0, start) + text.slice(end);
}
let code = lines.join('\n') + '\n';
code = cut(code, '    public partial class HdfResults\n    {\n        public static HdfResults FromJson', '    internal static class Converter');
code = cut(code, '    public class DateOnlyConverter', '}\n#pragma warning restore CS8618');
code = code.replace(/^\s*(new DateOnlyConverter\(\)|new TimeOnlyConverter\(\)|IsoDateTimeOffsetConverter\.Singleton),?\n/gm, '');
code = code.replace(/^\/\/ To parse this JSON[\s\S]*?(?=^#nullable)/m, '// Generated from ../Schemas by scripts/generate-hdf.sh. Do not edit.\n// Load documents with CyberAus.Trex.Hdf.HdfSerializer, which validates first.\n');
// An absent property must stay absent, but quicktype leaves some optional ones unannotated, so
// they would be written as null. The schemas allow an explicit null in only these places:
const requiredNullable = {
  RequirementDiff: ['before', 'after'],
  HdfRequirementChangeEvent: ['before', 'after', 'priorChecksum'],
};
// Optional and nullable: JsonElement keeps "absent" and "null" distinct.
const optionalNullable = { ComponentDiff: ['before', 'after'], BillOfMaterials: ['license'] };

// A non-nullable enum, struct or primitive is always written; WhenWritingNull is invalid on it.
const valueTypes = new Set(['long', 'double', 'bool', 'int',
  ...[...code.matchAll(/public (?:partial )?(?:enum|struct) (\w+)/g)].map(m => m[1])]);
let type = '';
const out = [];
const source = code.split('\n');
for (let i = 0; i < source.length; i++) {
  type = source[i].match(/^\s*public partial class (\w+)/)?.[1] ?? type;
  out.push(source[i]);
  const name = source[i].match(/^\s*\[JsonPropertyName\("([^"]+)"\)\]/)?.[1];
  if (!name || source[i - 1].includes('JsonIgnore') || source[i + 1].includes('JsonIgnore')) continue;
  if (requiredNullable[type]?.includes(name)) continue;
  let decl = i + 1;
  while (!/^\s*public /.test(source[decl])) decl++;
  if (valueTypes.has(source[decl].match(/public (\S+) /)?.[1])) continue;
  const indent = source[i].match(/^\s*/)[0];
  if (optionalNullable[type]?.includes(name)) {
    out.push(`${indent}[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]`);
    source[decl] = source[decl].replace(/public \S+ /, 'public JsonElement ');
  } else {
    out.push(`${indent}[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]`);
  }
}
code = out.join('\n');
// quicktype's custom check converters dereference without a null check.
code = code.replace('#pragma warning disable CS8603', '#pragma warning disable CS8603\n#pragma warning disable CS8602');
writeFileSync(outFile, code);
