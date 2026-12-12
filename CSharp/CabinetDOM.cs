using System.Xml;
 
namespace CabinetInfirmier.XML;
 
public class CabinetDOM {
 
    private XmlDocument doc;
    private XmlNode root;
    private XmlNamespaceManager nsmgr;
 
    public CabinetDOM(String filename) {
        doc = new XmlDocument();
        doc.Load(filename);
        root = doc.DocumentElement;
        // cabinet.xml a un espace de noms par defaut (pas de prefixe), donc root.Prefix vaut ""
        // En XPath on ne peut pas utiliser un prefixe vide c'est pour ça que GetXPath ajoute le prefixe "cb" à chaque appel

        nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace(root.Prefix, root.NamespaceURI);
    }
 
    public String GetNSPrefix() {
        return root.Prefix;
    }
 
    public String GetNSURI() {
        return root.NamespaceURI;
    }
 
    public XmlNodeList GetXPath(String expression, String nsPrefix, String nsURI) {
        nsmgr.AddNamespace(nsPrefix, nsURI);
        return root.SelectNodes(expression, nsmgr);
    }
 
    
    public uint Count(String nomBalise) {
        XmlElement rootElt = (XmlElement) root;
        XmlNodeList baliseNL = rootElt.GetElementsByTagName(nomBalise);
        return (uint)baliseNL.Count;
    }
 
    // vrai si chaque nomParent a une adresse avec rue code postal et ville
    // ex : HasAdresse("cabinet") ou HasAdresse("patient")
    public bool HasAdresse(String nomParent) {
        XmlNodeList adressesNL = GetXPath("//cb:" + nomParent + "/cb:adresse[cb:rue and cb:codePostal and cb:ville]", "cb", GetNSURI());
        XmlNodeList parentsNL = GetXPath("//cb:" + nomParent, "cb", GetNSURI());
        return adressesNL.Count == parentsNL.Count;
    }
 
    // vérifie le numéro de sécu d'un patient avec son sexe et sa date de naissance puis la cle
    public bool IsNumeroValide(XmlNode patient) {
        XmlElement patientElt = (XmlElement)patient;
        // nos données sont du texte dans les balises : on le lit avec InnerText
        // le numéro du patient est avant l'adresse dans le document, donc Item(0) est le bon
        String numero = patientElt.GetElementsByTagName("numéro").Item(0).InnerText;
        String sexe = patientElt.GetElementsByTagName("sexe").Item(0).InnerText;
        String naissance = patientElt.GetElementsByTagName("naissance").Item(0).InnerText; // aaaa-mm-jj
 
        // 15 chiffres : 13 chiffres puis la clé de 2 chiffres
        if (numero.Length != 15)
            return false;
        // 1er chiffre : 1 pour un homme, 2 pour une femme
        if (sexe == "M" && numero[0] != '1')
            return false;
        if (sexe == "F" && numero[0] != '2')
            return false;
        // chiffres 2 et 3 : l'année, chiffres 4 et 5 : le mois
        if (numero.Substring(1, 2) != naissance.Substring(2, 2))
            return false;
        if (numero.Substring(3, 2) != naissance.Substring(5, 2))
            return false;
        // la clé vaut 97 - (les 13 premiers chiffres modulo 97)
        long debut = Convert.ToInt64(numero.Substring(0, 13));
        long cle = Convert.ToInt64(numero.Substring(13, 2));
        return cle == 97 - debut % 97;
    }
 
    // pareil, mais on donne le nom du patient
    public bool IsNumeroValide(String nomPatient) {
        XmlNodeList patientsNL = GetXPath("//cb:patient[cb:nom='" + nomPatient + "']", "cb", GetNSURI());
        if (patientsNL.Count == 0)
            return false;
        return IsNumeroValide(patientsNL.Item(0));
    }
 
    // vrai si tous les numéros de sécu sont valides (on affiche ceux qui ne le sont pas)
    public bool AreTousNumerosValides() {
        bool tousValides = true;
        XmlElement rootElt = (XmlElement) root;
        XmlNodeList patientsNL = rootElt.GetElementsByTagName("patient");
        foreach (XmlNode patient in patientsNL) {
            XmlElement patientElt = (XmlElement)patient;
            if (!IsNumeroValide(patient)) {
                String nom = patientElt.GetElementsByTagName("nom").Item(0).InnerText;
                Console.WriteLine("  -> numéro invalide pour " + nom);
                tousValides = false;
            }
        }
        return tousValides;
    }
 
 
    // contrairement à la bagagerie, nos données sont du texte dans les balises :
    // on crée un élément qui contient du texte ex : <nom>Némard</nom>
    private XmlElement MakeElement(String nom, String texte) {
        XmlElement elt = doc.CreateElement(root.Prefix, nom, root.NamespaceURI);
        elt.AppendChild(doc.CreateTextNode(texte));
        return elt;
    }
 
    private XmlElement MakeInfirmier(String nom, String prenom, String id) {
        XmlElement infirmierElt = doc.CreateElement(root.Prefix, "infirmier", root.NamespaceURI);
        infirmierElt.SetAttribute("id", id);
        infirmierElt.AppendChild(MakeElement("nom", nom));
        infirmierElt.AppendChild(MakeElement("prénom", prenom));
        infirmierElt.AppendChild(MakeElement("photo", prenom + ".png"));
        return infirmierElt;
    }
 
    // l'id est le plus grand id connu + 1, la photo s'appelle prenom.png
    public void AddInfirmier(String nom, String prenom) {
        XmlElement rootElt = (XmlElement) root;
        int idMax = 0;
        XmlNodeList infirmiersNL = rootElt.GetElementsByTagName("infirmier");
        foreach (XmlNode infirmier in infirmiersNL) {
            XmlElement infirmierElt = (XmlElement)infirmier;
            int idExistant = Convert.ToInt32(infirmierElt.GetAttribute("id"));
            if (idExistant > idMax)
                idMax = idExistant;
        }
        // nouvel id sur 3 chiffres
        int nouvelId = idMax + 1;
        String id = nouvelId.ToString();
        if (nouvelId < 10)
            id = "00" + nouvelId;
        else if (nouvelId < 100)
            id = "0" + nouvelId;
 
        var nouvelInfirmier = MakeInfirmier(nom, prenom, id);
        var infirmiersLocation = rootElt.GetElementsByTagName("infirmiers").Item(0);
        infirmiersLocation?.AppendChild(nouvelInfirmier);
    }
 
    // etage et numero peuvent être null (ils sont facultatifs)
    private XmlElement MakeAdresse(String etage, String numero, String rue, String codePostal, String ville) {
        XmlElement adresseElt = doc.CreateElement(root.Prefix, "adresse", root.NamespaceURI);
        if (etage != null)
            adresseElt.AppendChild(MakeElement("étage", etage));
        if (numero != null)
            adresseElt.AppendChild(MakeElement("numéro", numero));
        adresseElt.AppendChild(MakeElement("rue", rue));
        adresseElt.AppendChild(MakeElement("codePostal", codePostal));
        adresseElt.AppendChild(MakeElement("ville", ville));
        return adresseElt;
    }
 
    // un patient qu'on vient de creer n'a pas de visite
    private XmlElement MakePatient(String nom, String prenom, String sexe, String naissance, String numeroSecu,
                                   XmlElement adresse) {
        XmlElement patientElt = doc.CreateElement(root.Prefix, "patient", root.NamespaceURI);
        patientElt.AppendChild(MakeElement("nom", nom));
        patientElt.AppendChild(MakeElement("prénom", prenom));
        patientElt.AppendChild(MakeElement("sexe", sexe));
        patientElt.AppendChild(MakeElement("naissance", naissance));
        patientElt.AppendChild(MakeElement("numéro", numeroSecu));
        patientElt.AppendChild(adresse);
        return patientElt;
    }
 
    public void AddPatient(String nom, String prenom, String sexe, String naissance, String numeroSecu,
                           String etage, String numero, String rue, String codePostal, String ville) {
        var adresse = MakeAdresse(etage, numero, rue, codePostal, ville);
        var patient = MakePatient(nom, prenom, sexe, naissance, numeroSecu, adresse);
        XmlElement rootElt = (XmlElement) root;
        var patientsLocation = rootElt.GetElementsByTagName("patients").Item(0);
        patientsLocation?.AppendChild(patient);
    }
 
    // une visite avec un acte, affectée à un infirmier
    private XmlElement MakeVisite(String date, String intervenant, String id, String type, String cle, String coef) {
        XmlElement acteElt = doc.CreateElement(root.Prefix, "acte", root.NamespaceURI);
        acteElt.SetAttribute("id", id);
        acteElt.SetAttribute("type", type);
        acteElt.SetAttribute("cle", cle);
        acteElt.SetAttribute("coef", coef);
 
        XmlElement visiteElt = doc.CreateElement(root.Prefix, "visite", root.NamespaceURI);
        visiteElt.SetAttribute("date", date);
        visiteElt.SetAttribute("intervenant", intervenant);
        visiteElt.AppendChild(acteElt);
        return visiteElt;
    }
 
    public void AddVisite(String nomPatient, String date, String intervenant,
                          String id, String type, String cle, String coef) {
        var visite = MakeVisite(date, intervenant, id, type, cle, coef);
        var patientLocation = GetXPath("//cb:patient[cb:nom='" + nomPatient + "']", "cb", GetNSURI()).Item(0);
        patientLocation?.AppendChild(visite);
    }
 
    // enregistre le document modifié dans un nouveau fichier (pour ne pas écraser cabinet.xml)
    public void Save(String filename) {
        doc.Save(filename);
    }
}