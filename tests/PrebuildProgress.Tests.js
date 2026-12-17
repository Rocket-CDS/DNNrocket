const fs = require('fs');
const path = require('path');
const vm = require('vm');
const assert = require('assert');

const template = fs.readFileSync(path.join(__dirname, '..', 'RocketTools', 'Themes', 'config-w3', '1.0', 'default', 'prebuildexportprocess.cshtml'), 'utf8');
const script = template.match(/<script>([\s\S]*?)<\/script>/)[1].replace('@Model.GetSettingInt("jobid")', '42');
assert.match(template, /id="prebuild-export-back"[\s\S]*?s-cmd="rockettools_exportprebuildexe"/);

function setup() {
    const panel = {};
    const nodes = {
        '#prebuild-export-status': { text: '' },
        '#prebuild-export-queued': { text: 'waiting' },
        '#prebuild-export-running': { text: 'running' },
        '#prebuild-export-error': { text: '' },
        '#prebuild-export-retrying': { text: 'retrying' },
        '#prebuild-export-back': {},
        '#toolsmodalcontainer': {}
    };
    const requests = [];
    const timers = [];
    let active = true;
    function wrap(element) {
        return {
            find: selector => wrap(nodes[selector]),
            text(value) { if (value === undefined) return element.text; element.text = value; return this; },
            show() { element.visible = true; return this; },
            hide() { element.visible = false; return this; },
            toggle(value) { element.visible = value; return this; },
            html(value) { element.html = value; return this; },
            trigger() { return this; }
        };
    }
    function $(element) { return wrap(element === '#toolsmodalcontainer' ? nodes[element] : element); }
    $.ajax = function (options) {
        const request = {
            options,
            done(fn) { this.success = fn; return this; },
            fail(fn) { this.failure = fn; return this; }
        };
        requests.push(request);
        return request;
    };
    vm.runInNewContext(script, {
        jQuery: $,
        document: { getElementById: () => panel, documentElement: { contains: () => active } },
        window: { setTimeout: fn => timers.push(fn) },
        simplisity_sessionpost: () => '{}',
        simplisity_getsystemkey: () => 'rockettools',
        simplisity_ConvertFormToJSON: () => '{}',
        simplisity_ConvertParamToJSON: fields => fields,
        encodeURIComponent
    });
    return { nodes, requests, timers, close: () => { active = false; } };
}

{
    const t = setup();
    assert.strictEqual(JSON.parse(decodeURIComponent(t.requests[0].options.data.paramjson)).jobid, '42');
    t.requests[0].success('queued');
    assert.strictEqual(t.nodes['#prebuild-export-status'].text, 'waiting');
    t.timers.shift()();
    t.requests[1].success('running');
    assert.strictEqual(t.nodes['#prebuild-export-status'].text, 'running');
    t.timers.shift()();
    t.requests[2].success('true');
    assert.strictEqual(t.requests[3].options.data.simplisity_cmd, 'rockettools_exportprebuildcomplete');
    t.requests[3].success('<p>complete</p>');
    assert.strictEqual(t.nodes['#toolsmodalcontainer'].html, '<p>complete</p>');
    assert.strictEqual(t.timers.length, 0);
}
{
    const t = setup();
    t.requests[0].failure();
    assert.strictEqual(t.nodes['#prebuild-export-error'].text, 'retrying');
    t.timers.shift()();
    t.requests[1].success('false: export failed');
    assert.strictEqual(t.nodes['#prebuild-export-error'].text, 'false: export failed');
    assert.strictEqual(t.nodes['#prebuild-export-back'].visible, true);
    assert.strictEqual(t.timers.length, 0);
}
{
    const t = setup();
    t.requests[0].success('true');
    t.requests[1].failure();
    assert.strictEqual(t.nodes['#prebuild-export-error'].text, 'retrying');
    t.close();
    t.timers.shift()();
    assert.strictEqual(t.requests.length, 2);
}
console.log('PASS: prebuild progress polling, errors, retries and completion');
