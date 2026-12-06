"""Prepare NEW local Docker credentials and TLS files only after user approval.

Without --generate this prints the plan and writes nothing. It never reads the
existing .env.mysql.local or replaces any existing credential/certificate file.
"""
from __future__ import annotations

import argparse
import datetime as dt
import ipaddress
import json
from pathlib import Path
import secrets


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--generate",action="store_true")
    parser.add_argument("--certificates-only",action="store_true")
    parser.add_argument("--tls-directory",default=".cache/mysql-tls/v2")
    options=parser.parse_args()
    root=Path(__file__).resolve().parents[1]
    env_path=root/".env.docker.local"
    cert_dir=root/options.tls_directory
    paths=[cert_dir/"ca.pem",cert_dir/"server-cert.pem",cert_dir/"server-key.pem"]
    if not options.certificates_only:
        paths.insert(0,env_path)
    for path in paths:
        if not path.resolve().is_relative_to(root):
            raise RuntimeError("Output path escapes the approved workspace")
    plan={"files":[str(path.relative_to(root)) for path in paths],
          "database":"runebound_day1","user":"runebound_day1",
          "tls":"CA verification and hostname verification enabled; SAN mysql, localhost, 127.0.0.1",
          "secrets":"New server private key; values are never printed" if options.certificates_only else "Random passwords and a new server private key; values are never printed",
          "existing_credentials":".env.mysql.local is not read or changed"}
    if not options.generate:
        print(json.dumps({"plan_only":True,**plan},indent=2))
        return
    if any(path.exists() for path in paths):
        raise RuntimeError("At least one output file already exists; refusing overwrite. Ask the user before proceeding.")
    from cryptography import x509
    from cryptography.hazmat.primitives import hashes,serialization
    from cryptography.hazmat.primitives.asymmetric import rsa
    from cryptography.x509.oid import ExtendedKeyUsageOID,NameOID
    now=dt.datetime.now(dt.timezone.utc)
    ca_key=rsa.generate_private_key(public_exponent=65537,key_size=2048)
    ca_name=x509.Name([x509.NameAttribute(NameOID.COMMON_NAME,"Runebound Local Development CA")])
    ca=(x509.CertificateBuilder().subject_name(ca_name).issuer_name(ca_name)
        .public_key(ca_key.public_key()).serial_number(x509.random_serial_number())
        .not_valid_before(now-dt.timedelta(minutes=5)).not_valid_after(now+dt.timedelta(days=365))
        .add_extension(x509.BasicConstraints(ca=True,path_length=0),critical=True)
        .add_extension(x509.KeyUsage(digital_signature=True,content_commitment=False,key_encipherment=False,data_encipherment=False,key_agreement=False,key_cert_sign=True,crl_sign=True,encipher_only=False,decipher_only=False),critical=True)
        .add_extension(x509.SubjectKeyIdentifier.from_public_key(ca_key.public_key()),critical=False)
        .add_extension(x509.AuthorityKeyIdentifier.from_issuer_public_key(ca_key.public_key()),critical=False)
        .sign(ca_key,hashes.SHA256()))
    server_key=rsa.generate_private_key(public_exponent=65537,key_size=2048)
    server_name=x509.Name([x509.NameAttribute(NameOID.COMMON_NAME,"mysql")])
    server=(x509.CertificateBuilder().subject_name(server_name).issuer_name(ca_name)
        .public_key(server_key.public_key()).serial_number(x509.random_serial_number())
        .not_valid_before(now-dt.timedelta(minutes=5)).not_valid_after(now+dt.timedelta(days=30))
        .add_extension(x509.BasicConstraints(ca=False,path_length=None),critical=True)
        .add_extension(x509.KeyUsage(digital_signature=True,content_commitment=False,key_encipherment=True,data_encipherment=False,key_agreement=False,key_cert_sign=False,crl_sign=False,encipher_only=False,decipher_only=False),critical=True)
        .add_extension(x509.SubjectKeyIdentifier.from_public_key(server_key.public_key()),critical=False)
        .add_extension(x509.AuthorityKeyIdentifier.from_issuer_public_key(ca_key.public_key()),critical=False)
        .add_extension(x509.SubjectAlternativeName([x509.DNSName("mysql"),x509.DNSName("localhost"),x509.IPAddress(ipaddress.ip_address("127.0.0.1"))]),critical=False)
        .add_extension(x509.ExtendedKeyUsage([ExtendedKeyUsageOID.SERVER_AUTH]),critical=False)
        .sign(ca_key,hashes.SHA256()))
    from cryptography.x509.verification import PolicyBuilder,Store
    PolicyBuilder().store(Store([ca])).time(now).build_server_verifier(x509.DNSName("mysql")).verify(server,[])
    cert_dir.mkdir(parents=True,exist_ok=True)
    outputs={
        cert_dir/"ca.pem":ca.public_bytes(serialization.Encoding.PEM),
        cert_dir/"server-cert.pem":server.public_bytes(serialization.Encoding.PEM),
        cert_dir/"server-key.pem":server_key.private_bytes(serialization.Encoding.PEM,serialization.PrivateFormat.PKCS8,serialization.NoEncryption()),
    }
    if not options.certificates_only:
        outputs[env_path] = ("MYSQL_ROOT_PASSWORD="+secrets.token_urlsafe(32)+"\nMYSQL_DATABASE=runebound_day1\nMYSQL_USER=runebound_day1\nMYSQL_PASSWORD="+secrets.token_urlsafe(32)+"\n").encode()
    for path,content in outputs.items():
        with path.open("xb") as output:
            output.write(content)
    print(json.dumps({"created":True,**plan},indent=2))


if __name__=="__main__":
    main()
