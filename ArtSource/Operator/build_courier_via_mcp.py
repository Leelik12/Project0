import socket,json, pathlib
root=pathlib.Path(__file__).resolve().parent
s=socket.create_connection(('127.0.0.1',9876),10);s.settimeout(550)
code="import runpy;runpy.run_path("+repr(str(root/'build_human_courier.py'))+",run_name='__main__')"
s.sendall(json.dumps({'type':'execute_code','params':{'code':code}}).encode()); data=b''
while len(data)<500000:
 k=s.recv(65536)
 if not k:break
 data+=k
 try:o=json.loads(data);break
 except ValueError:pass
print(data.decode('utf-8','replace')[-6500:])
