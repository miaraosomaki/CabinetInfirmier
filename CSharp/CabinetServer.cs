using System.Net;
using System.Text;
using System.Xml.Serialization;
using CabinetInfirmier.XML;

namespace CabinetInfirmier;

// Le serveur charge le cabinet depuis un fichier XML (désérialisation),
// puis il répond en HTTP : nom du cabinet ,nombres d'infirmiers/patients,
// XML du cabinet, page HTML d'une infirmière, CSS, page d'accueil,
// et il peut aussi recevoir un cabinet en POST /cabinet pour le sauvegarder

public class CabinetServer {

    private const string Prefix = "http://localhost:8080/";
    private const string XmlPath = "./data/xml/cabinet.xml";

    // le cabinet chargé en mémoire au début
    private Cabinet _cabinet; 

    // constructeur par défaut : on utilise le chemin XML par défaut
    public CabinetServer() : this(XmlPath) { }


    // on désérialise le fichier pour créer le Cabinet
    public CabinetServer(string XmlPath) {
        // désérialisation du fichier XML au démarrage via le XMLManager
        Console.WriteLine("lecture de fichier XML");
        XMLManager<Cabinet> serializer = new XMLManager<Cabinet>();
        _cabinet = serializer.Load(XmlPath);
        Console.WriteLine("Cabinet chargé : " + _cabinet._NomC +
                          " (" + _cabinet._Patients.listePatient.Count + " patients)");
    }

    // démarre le serveur HTTP et attend les requetes en boucle
    // chaque requete est traitée dans une tache séparée pour ne pas bloquer l'écoute
    public async Task Start() {
        HttpListener listener = new HttpListener();
        listener.Prefixes.Add(Prefix);
        listener.Start();
        Console.WriteLine("Serveur démarré sur " + Prefix);
        while (true) {
            HttpListenerContext context = await listener.GetContextAsync();
            _ = Task.Run(() => HandleRequest(context)); 
        }
    }

    // traite une requete selon son chemin (path)
    // renvoie du texte, du XML, du HTML ou du CSS
    // et gere les erreurs : 404 si la ressource est inconnue, 500 si exception
    private async Task HandleRequest(HttpListenerContext context) {
        HttpListenerRequest req = context.Request;
        HttpListenerResponse res = context.Response;
        string path = req.Url!.AbsolutePath;

        Console.WriteLine(req.HttpMethod + " " + path);

        try {
            string body;
            string contentType = "text/plain; charset=utf-8";

            switch (path) {

                // renvoie le nom du cabinet
                case "/nom":
                    body = _cabinet._NomC;
                    break;

                // renvoie le nombre d'infirmiers
                case "/infirmiers/nombre":
                    body = _cabinet._Infirmiers.listeInfirmier.Count.ToString();
                    break;

                // renvoie le nombre de patients
                case "/patients/nombre":
                    body = _cabinet._Patients.listePatient.Count.ToString();
                    break;

                // sérialise le cabinet en XML et renvoie le résultat
                case "/cabinet/xml": {
                    contentType = "application/xml";
                    var xml = new XmlSerializer(typeof(Cabinet));
                    using var writer = new StringWriter();
                    xml.Serialize(writer, _cabinet);
                    body = writer.ToString();
                    break;
                }

                case string p when p.StartsWith("/infirmiere/"): {
                    string id = p.Substring("/infirmiere/".Length);
                    string htmlPath = "./data/html/infirmiere_" + id + ".html";
                    XMLUtils.XslTransform(XmlPath, "./data/xslt/cabinet.xsl", htmlPath, "destinedId", id);
                    contentType = "text/html; charset=utf-8";
                    body = File.ReadAllText(htmlPath);
                    break;
                }

                // recoit un cabinet en XML (POST) le désérialise, le sauvegarde
                // et remplace le cabinet en mémoire
                case "/cabinet" when req.HttpMethod == "POST": {
                    using var reader = new StreamReader(req.InputStream, req.ContentEncoding);
                    string raw = await reader.ReadToEndAsync();

                    Cabinet recu;
                    using var stringReader = new StringReader(raw);
                    var xml = new XmlSerializer(typeof(Cabinet));
                    recu = (Cabinet)xml.Deserialize(stringReader)!;

                    XMLManager<Cabinet> manager = new XMLManager<Cabinet>();
                    manager.Save(XmlPath, recu);
                    _cabinet = recu;

                    body = "OK - cabinet '" + recu._NomC + "' reçu ("
                           + recu._Patients.listePatient.Count + " patients)";
                    break;
                }

                // page d'accueil, une liste les infirmieres avec un lien vers leur page
                // (avant localhost:8080 tout court donnait une 404)
                case "/": {
                    contentType = "text/html; charset=utf-8";
                    body = "<html lang='fr'><head><meta charset='UTF-8'/>"
                           + "<title>" + _cabinet._NomC + "</title>"
                           + "<link rel='stylesheet' type='text/css' href='/css/cabinet.css'/>"
                           + "</head><body>"
                           + "<h1>" + _cabinet._NomC + "</h1>"
                           + "<p>Choisissez une infirmière :</p><ul>";
                    foreach (Cabinet.Infirmier inf in _cabinet._Infirmiers.listeInfirmier) {
                        body += "<li><a href='/infirmiere/" + inf._IdI + "'>"
                                + inf._PrenomI + " " + inf._NomI + "</a></li>";
                    }
                    body += "</ul><p>Autres adresses : <a href='/nom'>/nom</a>, "
                            + "<a href='/patients/nombre'>/patients/nombre</a></p>"
                            + "</body></html>";
                    break;
                }

                // sert le fichier CSS demandé (sinon la page de l'infirmière
                // répondait 404 et s'affichait sans style)
                case string c when c.StartsWith("/css/"): {
                    contentType = "text/css; charset=utf-8";
                    body = File.ReadAllText("./data" + c);
                    break;
                }

                // chemin inconnu : on renvoie une 404
                default:
                    res.StatusCode = 404;
                    body = "Ressource inconnue : " + path;
                    break;
            }

            // on envoie la réponse au client
            byte[] buffer = Encoding.UTF8.GetBytes(body);
            res.ContentType = contentType;
            await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }
        catch (Exception e) {
            // en cas d'exception, on renvoie une 500 avec le message d'erreur
            res.StatusCode = 500;
            byte[] buffer = Encoding.UTF8.GetBytes("Erreur serveur : " + e.Message);
            await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }
        finally {
            res.Close();
        }
    }
}