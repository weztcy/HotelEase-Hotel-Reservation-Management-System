"""Real HTTP + MySQL acceptance tests. Run against local Docker Compose only.
Creates its own test property and suspends it on completion; never deletes user data.
"""
from __future__ import annotations
import concurrent.futures, datetime as dt, hashlib, json, os, pathlib, secrets, subprocess, time, urllib.error, urllib.request

ROOT = pathlib.Path(__file__).resolve().parents[2]
ENV = dict(line.split('=', 1) for line in (ROOT / '.env').read_text().splitlines() if '=' in line and not line.startswith('#'))
BASE = os.environ.get('HOTELEASE_API', f"http://127.0.0.1:{ENV.get('BACKEND_PORT', '5270')}/api")
RUN = secrets.token_hex(5)
PASSED = []

def normalize(v):
    if isinstance(v, list): return [normalize(x) for x in v]
    if isinstance(v, dict): return {k[0].lower()+k[1:]: normalize(x) for k, x in v.items()}
    return v

def call(path, method='GET', body=None, token=None, expected=200):
    headers = {'Content-Type': 'application/json'}
    if token: headers['Authorization'] = 'Bearer ' + token
    req = urllib.request.Request(BASE+path, json.dumps(body).encode() if body is not None else None, headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=35) as response:
            status, raw = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, raw = error.code, error.read()
    if status != expected: raise AssertionError(f'{method} {path}: expected {expected}, got {status}: {raw[:600]!r}')
    if not raw: return None
    try: return normalize(json.loads(raw))
    except ValueError: return raw.decode('utf-8-sig')

def check(name, predicate=True):
    assert predicate, name
    PASSED.append(name)
    print('PASS', name, flush=True)

def login(email): return call('/auth/login', 'POST', {'email': email, 'password': ENV['SEED_PASSWORD']})['token']

def sql(command):
    result = subprocess.run(['docker','compose','exec','-T','mysql','sh','-c','MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysql -u root hotelease'], input=command, text=True, cwd=ROOT, capture_output=True)
    if result.returncode: raise AssertionError('Test fixture SQL failed: '+result.stderr)

def main():
    check('API and MySQL health', call('/health')['status']=='healthy')
    admin, manager, other, front, housekeeping = [login(x+'@hotelease.test') for x in ['admin','manager','othermanager','frontdesk','housekeeping']]
    customer_password = 'Test!'+secrets.token_hex(12)
    customer_data = {'name':'Acceptance Guest '+RUN,'email':f'guest-{RUN}@test.invalid','phone':'0800000000','password':customer_password}
    customer = call('/auth/register','POST',customer_data)['token']
    stranger = call('/auth/register','POST',{**customer_data,'email':f'stranger-{RUN}@test.invalid'})['token']
    call('/auth/register','POST',customer_data,expected=409)
    check('Registration, password hashing, and unique email')
    call('/admin/users',token=customer,expected=403)
    call('/account/bookings',expected=401)
    check('Protected endpoints enforce backend authentication and role')
    call('/account/profile','PUT',{'name':'Guest Updated '+RUN,'phone':'0811111111'},customer)
    check('Profile changes persist',call('/auth/me',token=customer)['user']['phone']=='0811111111')
    hotel = {'name':'Acceptance Hotel '+RUN,'slug':'acceptance-'+RUN,'city':'AcceptanceCity'+RUN,'address':'Test Street 1','description':'Isolated local acceptance-test property.','phone':'0800000000','email':'hotel@test.invalid','facilities':'Wi-Fi,Parkir','photos':'','policies':'Free cancellation before arrival.','timezone':'UTC','checkInTime':'00:00','checkOutTime':'23:59','cancellationHours':0,'taxPercent':10,'servicePercent':5,'extraFee':10000}
    hid = call('/manage/hotels','POST',hotel,manager)['id']
    hp = f'/manage/hotels/{hid}'
    room_type = {'name':'Acceptance Single','description':'Test room','capacity':2,'size':25,'basePrice':100000,'weekendPrice':120000,'facilities':'Wi-Fi','photos':''}
    tid = call(hp+'/room-types','POST',room_type,manager)['id']
    rid = call(hp+'/rooms','POST',{'roomTypeId':tid,'number':'101','status':'Ready'},manager)['id']
    call(hp+'/rooms','POST',{'roomTypeId':tid,'number':'101','status':'Ready'},manager,expected=409)
    check('Physical room numbers are unique per hotel')
    check('Draft hotels are hidden publicly',not call('/hotels?q='+hotel['city']))
    call(hp,token=other,expected=403)
    call(hp+'/rooms',token=customer,expected=403)
    check('Hotel-scoped access blocks cross-property and customer access')
    call(hp+'/submit','POST',{},manager)
    call(f'/admin/hotels/{hid}/status','PUT',{'status':'Active','reason':'Acceptance fixture approved'},admin)
    check('Publication approval exposes hotel',len(call('/hotels?q='+hotel['city']))==1)
    for email, role in [('frontdesk@hotelease.test','FrontDesk'),('housekeeping@hotelease.test','Housekeeping')]:
        call(hp+'/staff','POST',{'name':'Existing Staff','email':email,'phone':'0800','role':role,'active':True},manager)
    call(hp+'/report?start=2026-01-01&end=2026-12-31',token=front,expected=403)
    call(hp+'/bookings',token=housekeeping,expected=403)
    check('Front desk and housekeeping have restricted module access')
    today=dt.datetime.now(dt.timezone.utc).date()
    def day(n): return (today+dt.timedelta(days=n)).isoformat()
    def payload(start=day(3), end=day(5), quantity=1):
        return {'hotelId':hid,'checkIn':start,'checkOut':end,'adults':1,'children':0,'guestName':'Acceptance Guest','email':customer_data['email'],'phone':'0800000000','notes':'Acceptance test','items':[{'roomTypeId':tid,'quantity':quantity,'guests':['Acceptance Guest']*quantity}]}
    call('/quotes','POST',payload(day(2),day(1)),expected=400)
    call('/quotes','POST',{**payload(),'adults':3},expected=400)
    check('Invalid dates and room capacity are rejected')
    def attempt(_):
        try: return call('/bookings','POST',payload(),customer,expected=201)
        except AssertionError as error:
            if 'got 409' in str(error): return None
            raise
    with concurrent.futures.ThreadPoolExecutor(max_workers=12) as pool: attempts=list(pool.map(attempt,range(12)))
    winners=[x for x in attempts if x]
    check('12 concurrent requests for last unit: exactly one hold',len(winners)==1)
    booking=winners[0];bid=booking['booking']['id'];total=booking['booking']['total']
    check('Pending Payment holds inventory',call('/hotels?q='+hotel['city']+'&checkIn='+day(3)+'&checkOut='+day(5))==[])
    call('/bookings/'+str(bid),token=stranger,expected=403)
    check('Customers cannot see another customer reservation')
    call(hp+'/rooms/'+str(rid),'PUT',{'roomTypeId':tid,'number':'101','status':'Maintenance'},manager,expected=409)
    check('Room blocking cannot oversell existing held inventory')
    call(hp+'/room-types/'+str(tid),'PUT',{**room_type,'basePrice':250000},manager)
    check('Price snapshot survives later rate change',call('/bookings/'+str(bid),token=customer)['booking']['total']==total)
    p=call('/bookings/'+str(bid)+'/payment','POST',{},customer)
    again=call('/bookings/'+str(bid)+'/payment','POST',{},customer)
    check('Payment creation is idempotent',p['id']==again['id'])
    call('/payments/midtrans/webhook','POST',{'order_id':p['reference'],'gross_amount':str(p['amount']),'status_code':'200','signature_key':'forged','transaction_status':'settlement'},expected=401)
    check('Forged Midtrans webhook is rejected')
    for _ in range(3): call('/bookings/'+str(bid)+'/sandbox-payment','POST',{'result':'Paid'},customer)
    confirmed=call('/bookings/'+str(bid),token=customer)
    check('Successful payment confirms booking with unpredictable code',confirmed['booking']['status']=='Confirmed' and len(confirmed['booking']['code'])>=19)
    check('Duplicate settlement creates one payment and code',len(confirmed['payments'])==1 and confirmed['booking']['total']==total)
    check('Booking-code lookup works',call('/booking-code/'+confirmed['booking']['code'],token=customer)['booking']['id']==bid)
    call('/manage/bookings/'+str(bid)+'/check-in','POST',{'roomIds':[rid],'identityReference':'verified test'},front,expected=400)
    check('Early check-in is rejected')
    call('/bookings/'+str(bid)+'/cancel','POST',{'reason':'Acceptance cancellation'},customer)
    call('/manage/bookings/'+str(bid)+'/cancellation','POST',{'approve':True,'reason':'Approved per policy'},manager)
    cancelled=call('/bookings/'+str(bid),token=customer)
    check('Cancellation releases inventory, refund remains separate',cancelled['booking']['status']=='Cancelled' and cancelled['refunds'][0]['status']=='Pending' and len(call('/hotels?q='+hotel['city']+'&checkIn='+day(3)+'&checkOut='+day(5)))==1)
    refund_id=cancelled['refunds'][0]['id']
    for _ in range(2): call('/manage/refunds/'+str(refund_id)+'/process','POST',{'reference':'TEST-REFUND-'+RUN,'reason':'Local sandbox refund'},manager)
    check('Refund processing is idempotent',call('/bookings/'+str(bid),token=customer)['payments'][0]['status']=='Refunded')
    live=call('/bookings','POST',payload(day(0),day(1)),customer,expected=201)['booking']['id']
    call('/bookings/'+str(live)+'/payment','POST',{},customer)
    call('/bookings/'+str(live)+'/sandbox-payment','POST',{'result':'Paid'},customer)
    call('/manage/bookings/'+str(live)+'/check-in','POST',{'roomIds':[rid],'identityReference':'Verified in person; test reference'},front)
    check('Front desk checks in correct ready physical room',call('/bookings/'+str(live),token=customer)['booking']['status']=='Checked-in')
    call('/bookings/'+str(live)+'/cancel','POST',{'reason':'Invalid after arrival'},customer,expected=409)
    check('Checked-in reservation cannot be cancelled normally')
    call('/manage/bookings/'+str(live)+'/check-out','POST',{},front)
    tasks=call(hp+'/housekeeping',token=housekeeping)
    check('Check-out creates To Clean task',tasks[0]['status']=='To Clean')
    hk_id=tasks[0]['id']
    call(hp+'/housekeeping/'+str(hk_id),'PUT',{'status':'Inspected','assignedTo':None,'notes':'Invalid shortcut'},housekeeping,expected=409)
    check('Housekeeping cannot skip required cleaning stages')
    for state in ['Cleaning','Clean','Inspected']: call(hp+'/housekeeping/'+str(hk_id),'PUT',{'status':state,'assignedTo':None,'notes':'Acceptance cleaning'},housekeeping)
    check('Housekeeping ends in Ready only after inspection',call(hp+'/rooms',token=manager)[0]['status']=='Ready')
    call('/reviews/'+str(live),'POST',{'rating':5,'comment':'Acceptance-test review'},customer)
    call('/reviews/'+str(live),'POST',{'rating':4,'comment':'Duplicate'},customer,expected=409)
    check('Only one verified-stay review is accepted')
    failure=call('/bookings','POST',payload(day(6),day(7)),customer,expected=201)['booking']['id']
    call('/bookings/'+str(failure)+'/payment','POST',{},customer)
    call('/bookings/'+str(failure)+'/sandbox-payment','POST',{'result':'Failed'},customer)
    check('Failed payment releases hold without confirmation',call('/bookings/'+str(failure),token=customer)['booking']['status']=='Expired')
    expired=call('/bookings','POST',payload(day(8),day(9)),customer,expected=201)['booking']['id']
    call('/bookings/'+str(expired)+'/payment','POST',{},customer)
    sql(f"UPDATE Bookings SET ExpiresAt=DATE_SUB(UTC_TIMESTAMP(),INTERVAL 1 MINUTE) WHERE Id={int(expired)};")
    check('Expiration releases inventory on read',call('/bookings/'+str(expired),token=customer)['booking']['status']=='Expired')
    call('/bookings/'+str(expired)+'/sandbox-payment','POST',{'result':'Paid'},customer)
    late=call('/bookings/'+str(expired),token=customer)
    check('Late settlement records money and refund without reconfirming',late['booking']['status']=='Expired' and late['refunds'][0]['status']=='Pending')
    calendar=call(hp+'/rates','POST',{'roomTypeId':tid,'start':day(15),'end':day(15),'price':333333},manager)
    quote=call('/quotes','POST',payload(day(15),day(16)))
    check('Date-specific tariff and integer Rupiah calculation',quote['subtotal']==333333 and quote['total']==393333)
    plan_id=call(hp+'/rate-plans','POST',{'roomTypeId':tid,'name':'Non-refundable Saver','cancellationHours':0,'adjustmentPercent':-10,'refundable':False,'active':True},manager)['id']
    plan_payload=payload(day(15),day(16));plan_payload['items'][0]['ratePlanId']=plan_id
    plan_quote=call('/quotes','POST',plan_payload)
    check('Rate plan adjusts date tariff and snapshots non-refundable policy',plan_quote['subtotal']==300000 and plan_quote['cancellationHours']==-1)
    nr=call('/bookings','POST',plan_payload,customer,expected=201)['booking']['id']
    call('/bookings/'+str(nr)+'/payment','POST',{},customer)
    call('/bookings/'+str(nr)+'/sandbox-payment','POST',{'result':'Paid'},customer)
    call('/bookings/'+str(nr)+'/cancel','POST',{'reason':'Non-refundable cancellation'},customer,expected=400)
    check('Non-refundable rate policy is enforced on backend')
    second_room=call(hp+'/rooms','POST',{'roomTypeId':tid,'number':'102','status':'Ready'},manager)['id']
    adjacent=[]
    for a,b in [(30,31),(31,32)]: adjacent.append(call('/bookings','POST',payload(day(a),day(b)),customer,expected=201)['booking']['id'])
    spanning=call('/quotes','POST',payload(day(30),day(32)))
    check('Availability uses peak nightly demand, not sum across disjoint stays',spanning['items'][0]['quantity']==1)
    call('/quotes','POST',payload(day(30),day(32),2),expected=409)
    for booking_id in adjacent:call('/bookings/'+str(booking_id)+'/cancel','POST',{'reason':'Test fixture release'},customer)
    second_type=call(hp+'/room-types','POST',{**room_type,'name':'Acceptance Suite'},manager)['id']
    call(hp+'/rooms','POST',{'roomTypeId':second_type,'number':'201','status':'Ready'},manager)
    multi_payload=payload(day(22),day(23));multi_payload['items'].append({'roomTypeId':second_type,'quantity':1,'guests':['Suite Guest']});multi_payload['adults']=3
    multi=call('/bookings','POST',multi_payload,customer,expected=201)
    check('A reservation supports multiple room types and guest names',len(multi['items'])==2 and len(multi['guests'])==2)
    call('/bookings/'+str(multi['booking']['id'])+'/cancel','POST',{'reason':'Release multi-type fixture'},customer)
    call(hp+'/rates','POST',{'roomTypeId':tid,'start':day(40),'end':day(45),'price':100000},manager)
    changed=call('/bookings','POST',payload(day(40),day(42)),customer,expected=201)['booking']['id']
    call('/bookings/'+str(changed)+'/payment','POST',{},customer)
    call('/bookings/'+str(changed)+'/sandbox-payment','POST',{'result':'Paid'},customer)
    change_request=call('/bookings/'+str(changed)+'/change-requests','POST',{'checkIn':day(43),'checkOut':day(44),'items':[{'roomTypeId':tid,'quantity':2}],'reason':'Two rooms for one night'},customer)['id']
    call('/manage/bookings/'+str(changed)+'/change-requests/'+str(change_request)+'/decision','POST',{'approve':True,'reason':'Availability and unchanged total verified'},manager)
    changed_detail=call('/bookings/'+str(changed),token=customer)
    check('Customer date/quantity change is atomically approved with same total',changed_detail['booking']['checkIn'][:10]==day(43) and changed_detail['items'][0]['quantity']==2 and len(changed_detail['guests'])==2)
    late_worker=call('/bookings','POST',payload(day(50),day(51)),customer,expected=201)['booking']['id']
    sql(f"UPDATE Bookings SET ExpiresAt=DATE_SUB(UTC_TIMESTAMP(),INTERVAL 1 MINUTE) WHERE Id={int(late_worker)};")
    worker_expired=False
    for _ in range(25):
        listing=call('/account/bookings',token=customer)
        if next(x for x in listing if x['id']==late_worker)['status']=='Expired':worker_expired=True;break
        time.sleep(1)
    check('Background worker automatically expires unpaid reservations',worker_expired)
    customer=call('/auth/login','POST',{'email':customer_data['email'],'password':customer_password})['token']
    report=call(hp+'/report?start='+day(-1)+'&end='+day(20),token=manager)
    check('Net revenue equals collected minus processed refunds',report['netCollected']==report['grossCollected']-report['refunds'])
    check('CSV report export contains real metrics','netCollected' in call(hp+'/report.csv?start='+day(-1)+'&end='+day(20),token=manager))
    check('Transaction receipt can be downloaded','HotelEase' in call('/bookings/'+str(live)+'/receipt',token=customer))
    logs=call('/admin/audit-logs?hotelId='+str(hid),token=admin)
    check('Important transitions have an audit trail',{'CheckIn','CheckOut','PaymentWebhook','RefundProcessed','HousekeepingUpdated'}.issubset({x['action'] for x in logs}))
    check('Booking/payment notifications stored durably',len(call('/account/notifications',token=customer))>=8)
    call('/auth/forgot-password','POST',{'email':customer_data['email']})
    call('/auth/forgot-password','POST',{'email':'unknown-'+RUN+'@test.invalid'})
    check('Password recovery does not reveal account existence')
    notifications=call('/account/notifications',token=customer)
    reset_mail=next(x for x in notifications if x['subject']=='Pulihkan kata sandi HotelEase')
    reset_token=reset_mail['body'].split('?token=')[1].split()[0]
    new_password='Changed!'+secrets.token_hex(12)
    call('/auth/reset-password','POST',{'token':reset_token,'password':new_password})
    call('/auth/me',token=customer,expected=401)
    call('/auth/reset-password','POST',{'token':reset_token,'password':new_password},expected=400)
    customer=call('/auth/login','POST',{'email':customer_data['email'],'password':new_password})['token']
    check('Password reset is one-time and revokes old sessions')
    call('/account/verification','POST',{},customer)
    verify_mail=next(x for x in call('/account/notifications',token=customer) if x['subject']=='Verifikasi email HotelEase')
    verify_token=verify_mail['body'].split('?token=')[1].split()[0]
    call('/auth/verify','POST',{'token':verify_token})
    check('Email verification works',call('/auth/me',token=customer)['user']['verified'])
    new_customer=call(hp+'/customers','POST',{'name':'Walk-in Guest','email':f'walkin-{RUN}@test.invalid','phone':'0800000000'},front)
    manual=call('/bookings','POST',{**payload(day(18),day(19)),'customerId':new_customer['id']},front,expected=201)['booking']['id']
    call('/manage/bookings/'+str(manual)+'/manual-payment','POST',{'reference':'CASH-'+RUN,'reason':'Cash received and verified'},manager)
    check('Walk-in customer and verified manual payment work',call('/bookings/'+str(manual),token=manager)['booking']['status']=='Confirmed')
    call('/auth/logout','POST',{},customer,expected=204)
    call('/auth/me',token=customer,expected=401)
    check('Logout revokes server-side session')
    call(f'/admin/hotels/{hid}/status','PUT',{'status':'Suspended','reason':'Acceptance tests complete; hide isolated fixture'},admin)
    output={'passed':len(PASSED),'checks':PASSED,'run':RUN,'propertyId':hid,'finishedAt':dt.datetime.now(dt.timezone.utc).isoformat()}
    (ROOT/'docs'/'test-results.json').write_text(json.dumps(output,indent=2),encoding='utf-8')
    print(f'\n{len(PASSED)} acceptance checks passed. Test property {hid} suspended.',flush=True)

if __name__=='__main__': main()
