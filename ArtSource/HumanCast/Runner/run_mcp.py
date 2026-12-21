import socket,json,sys
from pathlib import Path
p=Path(__file__).resolve().parent
code="import runpy;runpy.run_path("+repr(str(p/'build_runner.py'))+",run_name='__main__')"
s=socket.create_connection(('127.0.0.1',9876),10);s.settimeout(360);s.sendall(json.dumps({'type':'execute_code','params':{'code':code}}).encode());buf=b''
while True:
 d=s.recv(65536)
 if not d:break
 buf+=d
 try:r=json.loads(buf);break
 except ValueError:pass
print(buf.decode(errors='replace')[-3000:])
