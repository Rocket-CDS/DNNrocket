const fs = require('fs');
const path = require('path');
const vm = require('vm');
const assert = require('assert');
const template = fs.readFileSync(path.join(__dirname, '..', 'RocketTools', 'Themes', 'config-w3', '1.0', 'default', 'prebuildimport.cshtml'), 'utf8');
const script = template.match(/<script>([\s\S]*?)<\/script>/)[1];
assert.doesNotMatch(template, /executiontimeoutminutes|executionTimeoutMinutes/);
assert.match(template, /id="maxuploadsizemb"/);
assert.match(template, /w3-margin-bottom[\s\S]*id="prebuild-import-close"/);
function setup() {
    const nodes = {
        '#prebuild-import-close': { attributes: { 'data-jobid': '42' } },
        '#prebuild-import-close-error': {},
        '#prebuild-import-close-retry': { text: 'retry' },
        '#toolsmodal': {}, '#importfileupload': {}
    };
    let request;
    function wrap(node) {
        return {
            ready(fn) { fn(); return this; },
            on(event, fn) { node[event] = fn; return this; },
            attr(name) { return node.attributes[name]; },
            prop(name, value) { node[name] = value; return this; },
            text(value) { if (value === undefined) return node.text; node.text = value; return this; },
            show() { node.visible = true; return this; },
            hide() { node.visible = false; return this; }
        };
    }
    function $(value) { return wrap(typeof value === 'string' ? nodes[value] : value); }
    $.ajax = function (options) {
        request = { options, done(fn) { this.success = fn; return this; }, fail(fn) { this.failure = fn; return this; }, always(fn) { this.finished = fn; return this; } };
        return request;
    };
    const document = {};
    vm.runInNewContext(script, { $, document, simplisity_sessionpost: () => '{}', simplisity_getsystemkey: () => 'rockettools', simplisity_ConvertFormToJSON: () => '{}', simplisity_ConvertParamToJSON: fields => fields, encodeURIComponent });
    nodes['#prebuild-import-close'].click.call(nodes['#prebuild-import-close']);
    return { nodes, request };
}
{
    const t = setup();
    assert.strictEqual(JSON.parse(decodeURIComponent(t.request.options.data.paramjson)).jobid, '42');
    assert.strictEqual(t.request.options.data.simplisity_cmd, 'rockettools_acknowledgeimport');
    t.request.success('true'); t.request.finished();
    assert.strictEqual(t.nodes['#toolsmodal'].visible, false);
    assert.strictEqual(t.nodes['#prebuild-import-close'].disabled, false);
}
{
    const t = setup();
    t.request.success('ERROR: failed'); t.request.finished();
    assert.strictEqual(t.nodes['#prebuild-import-close-error'].text, 'ERROR: failed');
    assert.notStrictEqual(t.nodes['#toolsmodal'].visible, false);
}
{
    const t = setup();
    t.request.failure(); t.request.finished();
    assert.strictEqual(t.nodes['#prebuild-import-close-error'].text, 'retry');
    assert.notStrictEqual(t.nodes['#toolsmodal'].visible, false);
}
console.log('PASS: import completion acknowledgement and close; upload size control retained');
