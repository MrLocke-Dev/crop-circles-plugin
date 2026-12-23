# Toke's seized sites: names of long-gone darknet markets, each with a made-up onion address (56 random base32
# letters, the real v3 format, but it points nowhere) and a one-line description. Clicking one shows the FIB's
# "this hidden service has been seized" page. Writes the C# list (for CropCircles.cs) and the JS list (for the canvas).
import random, json, os
random.seed(420)
B32 = 'abcdefghijklmnopqrstuvwxyz234567'
def addr(): return ''.join(random.choice(B32) for _ in range(56)) + '.onion'
SITES = [
    ('AlphaBay', 'The biggest market on the network. Weed, guns and stolen logins, all paid in ScrapCoin.', 'market drugs weed guns alpha bay'),
    ('Hansa Market', 'Fast-growing market with escrow on every order. Thousands of vendors.', 'market drugs weed hansa escrow'),
    ('Dream Market', 'Long-running market for buds, clones and seeds. Trusted vendors only.', 'market drugs weed buds clones seeds dream'),
    ('Wall Street Market', 'Premium vendors, multisig escrow, no questions asked.', 'market drugs weed wall street'),
    ('Agora', 'Classic marketplace. Weed, gear and guides.', 'market drugs weed agora gear'),
    ('Evolution', 'Market and forum in one. Low fees, fast payouts.', 'market drugs weed evolution forum'),
    ('Sheep Marketplace', 'Simple, cheap, no vendor bond. Buy anything.', 'market drugs weed sheep'),
    ('Black Market Reloaded', 'Old-school market for guns and gear.', 'market guns weapons gear black reloaded'),
    ('Silk Road 2.0', 'The original is back. Same camel, new owners.', 'market drugs weed silk road silkroad camel'),
    ('Empire Market', 'Clean layout, huge catalogue, auto-shop vendors.', 'market drugs weed empire'),
    ('Hydra Market', 'Dead drops all over the island. Pick up your order in the bushes.', 'market drugs weed hydra drops'),
    ('Genesis Market', 'Stolen logins and bot fingerprints, sold by the thousand.', 'market logins accounts genesis bots'),
    ('DarkMarket', 'The biggest market after AlphaBay. Weed, pills and coin.', 'market drugs weed dark coin'),
    ('Nucleus Market', 'Stable, cheap and always online. Probably.', 'market drugs weed nucleus'),
    ('Abraxas', 'Weed and wax from top-rated growers.', 'market drugs weed abraxas wax grow growers'),
    ('Pandora', 'Open market for anything legal and very much not.', 'market drugs weed pandora'),
    ('Outlaw Market', 'Guns, ammo and armour, shipped to your base.', 'market guns weapons ammo armour outlaw'),
    ('Valhalla', 'Nordic market with strict vendor rules.', 'market drugs weed valhalla'),
    ('Berlusconi Market', 'Italian market. Clones, buds and guns.', 'market drugs weed guns clones berlusconi'),
    ('Cannazon', 'Weed only. The Amazon of buds.', 'market weed buds cannabis cannazon kush'),
    ('Monopoly Market', 'No wallets, no deposits: pay the vendor directly in SC.', 'market drugs weed monopoly coin sc'),
    ('Incognito Market', 'Weed, pills and a free coin mixer.', 'market drugs weed incognito coin mixer'),
    ('Grams', 'The search engine for the dark web. Find any listing.', 'search engine grams find'),
    ('Helix', 'Coin mixer. Send your ScrapCoin in, clean coin comes out.', 'coin crypto mixer helix sc bitcoin'),
    ('Bitcoin Fog', 'The oldest coin mixer on the network.', 'coin crypto mixer fog bitcoin sc'),
    ('Joker\'s Stash', 'Card dumps and fresh logins, by the bundle.', 'cards logins dumps joker stash accounts'),
    ('The Hidden Wiki', 'A directory of every site on the Toke network. Links updated daily.', 'wiki hidden directory links list'),
    ('Deer.io', 'Shop builder: open your own market in five minutes.', 'shop market deer builder'),
]
SITES = [(n, d, w, addr()) for n, d, w in SITES]
here = os.path.dirname(__file__)
with open(os.path.join(here, 'seized_sites.cs.txt'), 'w') as f:
    for n, d, w, a in SITES:
        f.write('            new[] { %s, %s, %s, %s },\n' % (json.dumps(n), json.dumps(a), json.dumps(d), json.dumps(w)))
with open(os.path.join(here, 'seized_sites.js.txt'), 'w') as f:
    f.write('const SEIZED = ' + json.dumps([[n, a, d, w] for n, d, w, a in SITES]) + ';\n')
print(len(SITES), SITES[0][3])
